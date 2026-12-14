using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>How one recipe went for the ApprenticeBot.</summary>
    public class RecipeResult
    {
        public RecipeResult(RecipeData recipe, float startTime)
        {
            Recipe = recipe;
            StartTime = startTime;
        }

        public RecipeData Recipe { get; }
        public string Name => Recipe.potionName;
        public float StartTime { get; }
        /// <summary>Brews started: each one ends in a potion, a fizzle, an explosion or an overfilled cauldron.</summary>
        public int Attempts;
        public int Explosions;
        public int Fizzles;
        /// <summary>Brews thrown away because the pour went past the silver band.</summary>
        public int PourMisses;
        public bool Solved;
        /// <summary>Game seconds from the first attempt until the potion was brewed.</summary>
        public float Seconds;
    }

    /// <summary>
    /// The sophisticated bot: an apprentice who plays like a thoughtful player.
    /// - Reads the recipe in the book before brewing it, and follows it: base liquid, each ingredient with its spells
    ///   (SLICE before HEAT), TO THE POT, MIX the right number of times, SERVE.
    /// - Pours like a person: watches the gauge, and when the liquid reaches the silver band it presses STOP after
    ///   its own reaction time (HumanTiming). Too little: it pours again. Too much: the potion can only fail, so it serves
    ///   it at once to empty the cauldron and starts over.
    /// - The order puzzle: the book writes the pairs that have a Law of the Cauldron side by side, without saying which
    ///   goes first. A bot that reads the laws (ReadsLaws) orders every pair by them. One that skips the laws guesses,
    ///   and learns: an explosion as X goes in means "X before the one already in the pot"; a perfect potion confirms
    ///   every guess in it; a fizzled one means that exact order was wrong, so it never tries it again.
    /// It knows only what the screen shows a player: the recipe, the laws, the gauge, what it holds - and it acts only
    /// through BotHands.
    /// </summary>
    public class ApprenticeBot : Bot
    {
        /// <summary>How long it waits for a button or the tutorial's arrow before it calls a step stuck.</summary>
        const float PatienceSeconds = 6f;
        const int MaxPoursPerBrew = 4;

        readonly HumanTiming timing;
        readonly List<RecipeResult> results = new List<RecipeResult>();
        /// <summary>"This ingredient goes in before that one", by ingredient id: read in the laws, or learned.</summary>
        readonly HashSet<(string first, string second)> knownOrder = new HashSet<(string first, string second)>();
        /// <summary>Ingredient orders that gave a fizzled potion.</summary>
        readonly HashSet<string> failedOrders = new HashSet<string>();

        public ApprenticeBot(Lab lab, BotHands hands, PlaytestRecorder recorder, HumanTiming timing, bool readsLaws, int seed)
            : base(lab, hands, recorder, seed)
        {
            this.timing = timing;
            ReadsLaws = readsLaws;
        }

        public bool ReadsLaws { get; }
        public HumanTiming Timing => timing;
        public int MaxAttemptsPerRecipe { get; set; } = 30;
        public IReadOnlyList<RecipeResult> Results => results;
        /// <summary>True when the bot stopped before the level was completed (time limit, too many attempts, stuck).</summary>
        public bool GaveUp { get; private set; }
        public string GaveUpReason { get; private set; }

        public override string Name => ReadsLaws ? "ApprenticeBot (reads the laws)" : "ApprenticeBot (skips the laws)";

        public override IEnumerator PlayLevel(float secondsLimit)
        {
            float giveUp = Time.time + secondsLimit;
            results.Clear();
            knownOrder.Clear();
            failedOrders.Clear();
            GaveUp = false;
            GaveUpReason = null;
            if (ReadsLaws) ReadTheLaws(lab.Level);

            RecipeData lastRead = null;
            while (!recorder.LevelCompleted)
            {
                if (Time.time > giveUp)
                {
                    Stop($"ran out of time ({secondsLimit:0} s)");
                    yield break;
                }
                RecipeData recipe = lab.Book.Current;
                if (recipe == null)
                {
                    yield return null;   // the last potion is brewed: the level is completed a frame later
                    continue;
                }
                RecipeResult result = ResultFor(recipe);
                if (result.Attempts >= MaxAttemptsPerRecipe)
                {
                    Stop($"{MaxAttemptsPerRecipe} attempts at {recipe.potionName}");
                    yield break;
                }
                if (recipe != lastRead)
                {
                    yield return ReadBook();
                    lastRead = recipe;
                }
                yield return Brew(recipe, result);
                if (GaveUp) yield break;
            }
        }

        /// <summary>One attempt at the recipe, from an empty cauldron to SERVE (or to an explosion).</summary>
        IEnumerator Brew(RecipeData recipe, RecipeResult result)
        {
            result.Attempts++;

            yield return PourIntoBand(recipe);
            if (GaveUp) yield break;
            if (lab.Cauldron.Level > recipe.pourMax)
            {
                result.PourMisses++;
                yield return Do(BrewActionId.Serve);   // it can only fizzle; serving empties the cauldron
                yield break;
            }

            List<RecipeStep> order = PlanOrder(recipe);
            var inPot = new List<string>();
            int explosionsBefore = recorder.Explosions;
            foreach (RecipeStep step in order)
            {
                yield return Take(step.ingredient);
                if (GaveUp) yield break;
                if (step.prep.Includes(Prep.Sliced)) yield return Do(BrewActionId.Slice);
                if (GaveUp) yield break;
                if (step.prep.Includes(Prep.Heated)) yield return Do(BrewActionId.Heat);
                if (GaveUp) yield break;
                yield return Do(BrewActionId.DropInPot);
                if (GaveUp) yield break;
                if (recorder.Explosions > explosionsBefore)
                {
                    result.Explosions++;
                    LearnFromExplosion(step.ingredient.Id, inPot, recipe);
                    failedOrders.Add(OrderKey(order));
                    yield break;
                }
                inPot.Add(step.ingredient.Id);
            }

            for (int i = 0; i < recipe.mixTimes; i++)
            {
                yield return Do(BrewActionId.Mix);
                if (GaveUp) yield break;
            }

            int brewedBefore = recorder.Brewed;
            yield return Do(BrewActionId.Serve);
            if (GaveUp) yield break;
            if (recorder.Brewed > brewedBefore)
            {
                result.Solved = true;
                result.Seconds = Time.time - result.StartTime;
                LearnFromSuccess(order, recipe);
            }
            else
            {
                result.Fizzles++;
                failedOrders.Add(OrderKey(order));
            }
        }

        /// <summary>
        /// POUR, watch the gauge, and press STOP a reaction time after the liquid reaches the silver band.
        /// Public so a test can measure pouring alone. Afterwards the cauldron's level is what this player reached.
        /// </summary>
        public IEnumerator PourIntoBand(RecipeData recipe)
        {
            for (int pours = 0; pours < MaxPoursPerBrew && lab.Cauldron.Level < recipe.pourMin; pours++)
            {
                yield return Think();
                bool pressed = false;
                yield return hands.PressWhenPossible(BrewActionId.Pour, PatienceSeconds, ok => pressed = ok);
                if (!pressed)
                {
                    Stop("couldn't press POUR");
                    yield break;
                }
                // the kettle flies in first; then the liquid flows and the player watches the gauge
                while (lab.Runner.IsBusy && !lab.Pour.IsPouring) yield return null;
                while (lab.Pour.IsPouring && lab.Cauldron.Level < recipe.pourMin) yield return null;
                if (lab.Pour.IsPouring)
                {
                    yield return new WaitForSeconds(timing.Reaction());
                    hands.Press(BrewActionId.StopPour);   // does nothing if the pour already stopped by itself
                }
                yield return UntilIdle();
            }
        }

        /// <summary>Opens the book, reads the recipe, closes it - the tutorial's first step, and good sense anyway.</summary>
        IEnumerator ReadBook()
        {
            yield return Think();
            if (!hands.Click(lab.Lectern)) yield break;
            yield return null;
            yield return null;   // the book opens a frame after the click
            yield return new WaitForSeconds(timing.Reading());
            hands.CloseBook();
            yield return null;
        }

        IEnumerator Take(IngredientData ingredient)
        {
            ShelfItem item = lab.Shelf.Find(ingredient.Id);
            if (item == null)
            {
                Stop($"{ingredient.displayName} isn't on the shelf");
                yield break;
            }
            yield return Think();
            bool clicked = false;
            yield return hands.ClickWhenPossible(item, PatienceSeconds, ok => clicked = ok);
            if (!clicked)
            {
                Stop($"couldn't take {ingredient.displayName}");
                yield break;
            }
            yield return UntilIdle();
        }

        IEnumerator Do(BrewActionId action)
        {
            yield return Think();
            bool pressed = false;
            yield return hands.PressWhenPossible(action, PatienceSeconds, ok => pressed = ok);
            if (!pressed)
            {
                Stop($"couldn't press {action}");
                yield break;
            }
            yield return UntilIdle();
        }

        IEnumerator Think()
        {
            yield return new WaitForSeconds(timing.Think());
        }

        void Stop(string reason)
        {
            GaveUp = true;
            GaveUpReason = reason;
        }

        RecipeResult ResultFor(RecipeData recipe)
        {
            foreach (RecipeResult result in results)
            {
                if (result.Recipe == recipe) return result;
            }
            var added = new RecipeResult(recipe, Time.time);
            results.Add(added);
            return added;
        }

        // ---------- the order puzzle ----------

        void ReadTheLaws(LevelData level)
        {
            foreach ((string first, string second) law in Laws(level)) knownOrder.Add(law);
        }

        static IEnumerable<(string first, string second)> Laws(LevelData level)
        {
            if (level == null) yield break;
            foreach (OrderRule law in level.laws)
            {
                if (law != null && law.first != null && law.second != null) yield return (law.first.Id, law.second.Id);
            }
        }

        /// <summary>
        /// The pairs of this recipe whose order the book leaves open: both ingredients are in the recipe and a Law of
        /// the Cauldron is about them (the book writes such pairs side by side).
        /// </summary>
        List<(string a, string b)> OpenPairs(RecipeData recipe)
        {
            var ids = new HashSet<string>(Steps(recipe).Select(step => step.ingredient.Id));
            var pairs = new List<(string a, string b)>();
            foreach ((string first, string second) law in Laws(lab.Level))
            {
                if (ids.Contains(law.first) && ids.Contains(law.second)) pairs.Add((law.first, law.second));
            }
            return pairs;
        }

        static List<RecipeStep> Steps(RecipeData recipe)
        {
            return recipe.steps.Where(step => step != null && step.ingredient != null).ToList();
        }

        /// <summary>
        /// The recipe in the book's order, except that each group of ingredients joined by open pairs fills its places
        /// in an order the bot believes: everything it knows (read or learned), the rest guessed, never a failed order.
        /// </summary>
        List<RecipeStep> PlanOrder(RecipeData recipe)
        {
            List<RecipeStep> written = Steps(recipe);
            List<List<int>> groups = OpenGroups(written, OpenPairs(recipe));
            List<RecipeStep> order = written;
            for (int tries = 0; tries < 50; tries++)
            {
                order = new List<RecipeStep>(written);
                foreach (List<int> group in groups)
                {
                    List<RecipeStep> arranged = ArrangeRandomly(group.Select(index => written[index]).ToList());
                    for (int k = 0; k < group.Count; k++) order[group[k]] = arranged[k];
                }
                if (!failedOrders.Contains(OrderKey(order))) break;
            }
            return order;
        }

        /// <summary>Groups of step indices (each sorted) joined by open pairs: their order is the puzzle.</summary>
        static List<List<int>> OpenGroups(List<RecipeStep> steps, List<(string a, string b)> pairs)
        {
            var groupOf = new int[steps.Count];
            for (int i = 0; i < steps.Count; i++) groupOf[i] = i;
            foreach ((string a, string b) pair in pairs)
            {
                int ia = steps.FindIndex(step => step.ingredient.Id == pair.a);
                int ib = steps.FindIndex(step => step.ingredient.Id == pair.b);
                int from = groupOf[ib];
                int to = groupOf[ia];
                for (int i = 0; i < steps.Count; i++)
                {
                    if (groupOf[i] == from) groupOf[i] = to;   // merge b's group into a's
                }
            }
            return Enumerable.Range(0, steps.Count)
                .GroupBy(index => groupOf[index])
                .Select(group => group.OrderBy(index => index).ToList())
                .Where(group => group.Count > 1)
                .ToList();
        }

        /// <summary>A random order of these ingredients that keeps every "before" the bot knows about.</summary>
        List<RecipeStep> ArrangeRandomly(List<RecipeStep> members)
        {
            var left = new List<RecipeStep>(members);
            var arranged = new List<RecipeStep>();
            while (left.Count > 0)
            {
                // the ones that nothing still waiting has to come before
                List<RecipeStep> free = left
                    .Where(candidate => !left.Any(other => other != candidate && knownOrder.Contains((other.ingredient.Id, candidate.ingredient.Id))))
                    .ToList();
                if (free.Count == 0) free = left;   // the notes contradict each other: just guess
                RecipeStep next = free[random.Next(free.Count)];
                arranged.Add(next);
                left.Remove(next);
            }
            return arranged;
        }

        /// <summary>
        /// BOOM as `dropped` went in: it must go before an ingredient already in the pot that it is paired with. If
        /// there are several, the student's sentence ("BOOM! X has to go in before Y...") names the one - the bot only
        /// checks which of them the sentence mentions, as a player would.
        /// </summary>
        void LearnFromExplosion(string dropped, List<string> inPot, RecipeData recipe)
        {
            var suspects = new List<RecipeStep>();
            foreach ((string a, string b) pair in OpenPairs(recipe))
            {
                string partner = pair.a == dropped ? pair.b : pair.b == dropped ? pair.a : null;
                if (partner == null || !inPot.Contains(partner)) continue;
                suspects.Add(Steps(recipe).First(step => step.ingredient.Id == partner));
            }
            List<RecipeStep> named = suspects
                .Where(step => !string.IsNullOrEmpty(step.ingredient.displayName) && recorder.LastSpeech.Contains(step.ingredient.displayName))
                .ToList();
            foreach (RecipeStep partner in named.Count > 0 ? named : suspects)
            {
                knownOrder.Remove((partner.ingredient.Id, dropped));
                knownOrder.Add((dropped, partner.ingredient.Id));
            }
        }

        /// <summary>A perfect potion: every open pair was in the right order.</summary>
        void LearnFromSuccess(List<RecipeStep> order, RecipeData recipe)
        {
            List<string> ids = order.Select(step => step.ingredient.Id).ToList();
            foreach ((string a, string b) pair in OpenPairs(recipe))
            {
                bool aFirst = ids.IndexOf(pair.a) < ids.IndexOf(pair.b);
                string first = aFirst ? pair.a : pair.b;
                string second = aFirst ? pair.b : pair.a;
                knownOrder.Remove((second, first));
                knownOrder.Add((first, second));
            }
        }

        static string OrderKey(List<RecipeStep> order)
        {
            return string.Join(">", order.Select(step => step.ingredient.Id));
        }
    }
}
