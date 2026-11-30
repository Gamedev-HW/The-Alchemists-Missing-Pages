using System.Collections.Generic;
using NUnit.Framework;
using static PotionLab.Tests.TestData;

namespace PotionLab.Tests
{
    public class TutorialProgressTests
    {
        // the tutorial level: Moonlight Elixir = Moonstone sliced, 2 stirs
        // steps: 0 OpenBook, 1 CloseBook, 2 Pour, 3 Pick, 4 Slice, 5 Drop, 6 Mix(2), 7 Serve
        TutorialProgress progress;
        BrewSnapshot lab;

        [SetUp]
        public void SetUp()
        {
            progress = new TutorialProgress(TutorialPlanner.Plan(Steps(Step("moonstone", Prep.Sliced)), 2, true));
            lab = new BrewSnapshot { PourMin = 0.40f, InPot = new List<string>() };
        }

        static PlayerClick Button(BrewActionId id)
        {
            return PlayerClick.OnButton(id);
        }

        void Reach(GuideKind kind)
        {
            // plays the tutorial correctly until the given step
            while (progress.Current.Kind != kind)
            {
                GuideStep step = progress.Current;
                switch (step.Kind)
                {
                    case GuideKind.OpenBook: lab.BookOpen = true; break;
                    case GuideKind.CloseBook: lab.BookOpen = false; break;
                    case GuideKind.Pour: lab.Level = 0.5f; break;
                    case GuideKind.PickIngredient: lab.HeldId = step.IngredientId; break;
                    case GuideKind.Spell: lab.HeldPrep |= step.Spell; break;
                    case GuideKind.DropInPot:
                        lab.HeldId = null;
                        lab.InPot = new List<string> { step.IngredientId };
                        break;
                    case GuideKind.Mix: lab.Mixes = step.Count; break;
                }
                progress.Update(lab);
            }
        }

        [Test]
        public void StartsByAskingToOpenTheBook_AndOnlyTheLecternWorks()
        {
            Assert.AreEqual(GuideKind.OpenBook, progress.Current.Kind);
            Assert.IsTrue(progress.Allows(PlayerClick.On(ClickKind.Lectern)));
            Assert.IsFalse(progress.Allows(PlayerClick.On(ClickKind.Cauldron)));
            Assert.IsFalse(progress.Allows(PlayerClick.OnIngredient("moonstone")));
            Assert.IsFalse(progress.Allows(Button(BrewActionId.Pour)));
        }

        [Test]
        public void OpeningAndClosingTheBook_MovesOnToPour()
        {
            lab.BookOpen = true;
            Assert.IsTrue(progress.Update(lab));
            Assert.AreEqual(GuideKind.CloseBook, progress.Current.Kind);
            Assert.IsFalse(progress.Allows(PlayerClick.On(ClickKind.Lectern)), "the lectern is done");

            lab.BookOpen = false;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.Pour, progress.Current.Kind);
        }

        [Test]
        public void Update_ReturnsFalseWhenNothingChanged()
        {
            Assert.IsFalse(progress.Update(lab));
        }

        [Test]
        public void Pour_AllowsPourAndStop_AndWaitsForTheSilverBand()
        {
            Reach(GuideKind.Pour);
            Assert.IsTrue(progress.Allows(Button(BrewActionId.Pour)));
            Assert.IsTrue(progress.Allows(Button(BrewActionId.StopPour)));
            Assert.IsFalse(progress.Allows(Button(BrewActionId.Mix)));

            lab.Busy = true;
            lab.Pouring = true;
            lab.Level = 0.5f;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.Pour, progress.Current.Kind, "still pouring");

            lab.Busy = false;
            lab.Pouring = false;
            lab.Level = 0.3f;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.Pour, progress.Current.Kind, "stopped below the band: pour again");

            lab.Level = 0.45f;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.PickIngredient, progress.Current.Kind);
        }

        [Test]
        public void PickIngredient_OnlyAllowsTheRecipesIngredient()
        {
            Reach(GuideKind.PickIngredient);
            Assert.IsTrue(progress.Allows(PlayerClick.OnIngredient("moonstone")));
            Assert.IsFalse(progress.Allows(PlayerClick.OnIngredient("nightbell")));
            Assert.IsFalse(progress.Allows(Button(BrewActionId.Slice)));
        }

        [Test]
        public void PickIngredient_WaitsUntilItHasLanded()
        {
            Reach(GuideKind.PickIngredient);
            lab.HeldId = "moonstone";
            lab.Busy = true;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.PickIngredient, progress.Current.Kind);

            lab.Busy = false;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.Spell, progress.Current.Kind);
        }

        [Test]
        public void Spell_OnlyAllowsTheRightSpell()
        {
            Reach(GuideKind.Spell);
            Assert.IsTrue(progress.Allows(Button(BrewActionId.Slice)));
            Assert.IsFalse(progress.Allows(Button(BrewActionId.Heat)));
            Assert.IsFalse(progress.Allows(Button(BrewActionId.DropInPot)));
        }

        [Test]
        public void PuttingTheIngredientBack_GoesBackToPickingItUp()
        {
            Reach(GuideKind.Spell);
            lab.HeldId = null;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.PickIngredient, progress.Current.Kind);
        }

        [Test]
        public void DroppingIn_DoesNotCountAsPuttingBack()
        {
            Reach(GuideKind.DropInPot);
            lab.HeldId = null;
            lab.InPot = new List<string> { "moonstone" };
            progress.Update(lab);
            Assert.AreEqual(GuideKind.Mix, progress.Current.Kind);
        }

        [Test]
        public void Mix_CountsEveryStir_ThenOnlyServeIsAllowed()
        {
            Reach(GuideKind.Mix);
            lab.Mixes = 1;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.Mix, progress.Current.Kind, "one of two stirs");
            Assert.IsTrue(progress.Allows(Button(BrewActionId.Mix)));

            lab.Mixes = 2;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.Serve, progress.Current.Kind);
            Assert.IsFalse(progress.Allows(Button(BrewActionId.Mix)), "no stirring too much");
            Assert.IsTrue(progress.Allows(Button(BrewActionId.Serve)));
        }

        [Test]
        public void ServingThePotion_FinishesTheTutorial_AndFreesEveryClick()
        {
            Reach(GuideKind.Serve);
            lab.Brewed = 1;
            progress.Update(lab);
            Assert.IsTrue(progress.IsFinished);
            Assert.IsTrue(progress.Allows(PlayerClick.OnIngredient("nightbell")));
            Assert.IsTrue(progress.Allows(PlayerClick.On(ClickKind.Cauldron)));
        }

        [Test]
        public void SeveralFinishedSteps_AreSkippedTogether()
        {
            // the book was read and closed, and the cauldron already holds enough liquid
            lab.Level = 0.5f;
            lab.BookOpen = true;
            progress.Update(lab);
            lab.BookOpen = false;
            progress.Update(lab);
            Assert.AreEqual(GuideKind.PickIngredient, progress.Current.Kind);
        }
    }
}
