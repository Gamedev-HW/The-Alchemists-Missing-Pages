using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace PotionLab.EditorTools
{
    /// <summary>
    /// Builds the canvas: the goal line, the bar with three buttons, the name panel, the speech bubble, the recipe book,
    /// the LEVELS button, the tutorial's arrow, the level complete panel and the level menu (later ones draw on top).
    /// Every widget gets the small view component that keeps it up to date.
    /// </summary>
    public static class UIBuilder
    {
        static readonly Color Ink = new Color(0.24f, 0.14f, 0.07f);
        static readonly Color Cream = new Color(0.95f, 0.89f, 0.74f);
        static readonly Color Gold = new Color(0.94f, 0.78f, 0.42f);
        static readonly Color Faded = new Color(0.85f, 0.8f, 0.68f);
        static readonly Color HintColor = new Color(0.7f, 0.65f, 0.55f);
        static readonly Color InkFaded = new Color(0.35f, 0.24f, 0.15f);
        static readonly string[] PlaqueNames = { "slice", "heat", "topot", "pour", "stop", "mix", "serve" };

        public static void Build(SceneContext context)
        {
            GameObject canvas = BuildCanvas();
            RectTransform frame = BuildFrame(canvas.transform);
            Wiring.Set(canvas.AddComponent<ScreenFitter>(), "frame", frame);

            Text goal = BuildGoalLine(frame);
            BuildActionBar(context, frame);
            BuildSelectionPanel(frame);
            RectTransform speech = BuildSpeechBubble(frame);
            RectTransform book = BuildRecipeBook(context, frame);
            Button levelsButton = BuildLevelsButton(frame);
            BuildTutorialGuide(context, frame);
            LevelCompleteView complete = BuildLevelComplete(frame);
            LevelMenuView menu = BuildLevelMenu(frame);
            UnityEventTools.AddPersistentListener(levelsButton.onClick, menu.Open);
            context.Add(menu);
            // Back / Esc: the level complete panel first, then the menu (the book was put first by BuildRecipeBook);
            // when nothing else used the press, it opens the menu - just before the last handler, "press again to quit"
            context.backHandlers.Insert(0, menu);
            context.backHandlers.Insert(0, complete);
            context.backHandlers.Insert(context.backHandlers.Count - 1, menu.gameObject.AddComponent<OpenMenuOnBack>());

            var phoneScaler = canvas.AddComponent<PhoneTextScaler>();
            Wiring.SetArray(phoneScaler, "panels", new[] { book, speech, goal.rectTransform });
        }

        static GameObject BuildCanvas()
        {
            var go = new GameObject("Game UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            // what the editor shows; in Play mode the ScreenFitter takes over and fits the frame to the screen
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ScreenFitter.DesignWidth, ScreenFitter.DesignHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            return go;
        }

        /// <summary>A centred 1920x1080 frame: every position below is in the pixels of the art layout.</summary>
        static RectTransform BuildFrame(Transform canvas)
        {
            RectTransform frame = UIFactory.NewRect("Frame", canvas, 0f, 0f, ScreenFitter.DesignWidth, ScreenFitter.DesignHeight);
            frame.anchorMin = new Vector2(0.5f, 0.5f);
            frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = Vector2.zero;
            return frame;
        }

        static Text BuildGoalLine(RectTransform frame)
        {
            Text goal = UIFactory.NewText("Goal", frame, 340f, 1050f, 640f, 44f, 26, Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            goal.rectTransform.pivot = new Vector2(0f, 0.5f);   // grows to the right when enlarged on phones
            goal.rectTransform.anchoredPosition = new Vector2(20f, 1050f);
            Wiring.Set(goal.gameObject.AddComponent<GoalLabel>(), "label", goal);
            return goal;
        }

        static void BuildActionBar(SceneContext context, RectTransform frame)
        {
            Image bar = UIFactory.NewImage("Bar", frame, ArtFinder.FindSprite("ui_bar"), 960f, 100f, 1920f, 200f, true);
            float[] columns = { 250f, 560f, 870f };
            var buttons = new Button[columns.Length];
            var plaques = new Image[columns.Length];
            Sprite normal = ArtFinder.FindSprite("ui_btn_normal");
            Sprite[] english = Plaques("_en");
            for (int i = 0; i < columns.Length; i++)
            {
                Image image = UIFactory.NewImage("Button " + (i + 1), frame, normal, columns[i], 72f, 140f, 140f, true);
                buttons[i] = UIFactory.NewButton(image, Selectable.Transition.SpriteSwap);
                buttons[i].spriteState = new SpriteState
                {
                    highlightedSprite = ArtFinder.FindSprite("ui_btn_hover"),
                    pressedSprite = ArtFinder.FindSprite("ui_btn_pressed"),
                    disabledSprite = ArtFinder.FindSprite("ui_btn_disabled")
                };
                plaques[i] = UIFactory.NewImage("Plaque " + (i + 1), frame, null, columns[i], 158f, 300f, 84f, false);
            }
            // what the editor shows before Play: POUR, MIX, SERVE
            plaques[0].sprite = english[(int)BrewActionId.Pour];
            plaques[1].sprite = english[(int)BrewActionId.Mix];
            plaques[2].sprite = english[(int)BrewActionId.Serve];

            var view = context.Add(bar.gameObject.AddComponent<ActionBarView>());
            Wiring.SetArray(view, "buttons", buttons);
            Wiring.SetArray(view, "plaques", plaques);
            Wiring.SetArray(view, "englishPlaqueSprites", english);
            Wiring.SetArray(view, "hebrewPlaqueSprites", Plaques("_he"));
            Wiring.Set(view, "normalButton", normal);
            Wiring.Set(view, "stopButton", ArtFinder.FindSprite("ui_btn_active"));
        }

        static Sprite[] Plaques(string language)
        {
            var sprites = new Sprite[PlaqueNames.Length];
            for (int i = 0; i < PlaqueNames.Length; i++) sprites[i] = ArtFinder.FindSprite("ui_plaque_" + PlaqueNames[i] + language);
            return sprites;
        }

        static void BuildSelectionPanel(RectTransform frame)
        {
            Image panel = UIFactory.NewImage("Name Panel", frame, ArtFinder.FindSprite("ui_name_panel"), 1500f, 100f, 640f, 170f, true);
            Image icon = UIFactory.NewImage("Panel Icon", frame, ArtFinder.FindSprite("ui_icon_cauldron"), 1270f, 100f, 110f, 110f, false);
            icon.preserveAspect = true;
            Text title = UIFactory.NewText("Panel Name", frame, 1560f, 116f, 470f, 60f, 30, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShrinkToFit(title, 16, 32);
            var badges = new Image[3];
            for (int i = 0; i < badges.Length; i++)
            {
                badges[i] = UIFactory.NewImage("Badge " + (i + 1), frame, null, 1504f + i * 56f, 58f, 46f, 46f, false);
                badges[i].enabled = false;
            }

            var view = panel.gameObject.AddComponent<SelectionPanelView>();
            Wiring.Set(view, "icon", icon);
            Wiring.Set(view, "title", title);
            Wiring.SetArray(view, "badges", badges);
            Wiring.Set(view, "cauldronIcon", ArtFinder.FindSprite("ui_icon_cauldron"));
            Wiring.Set(view, "rawBadge", ArtFinder.FindSprite("ui_badge_raw"));
            Wiring.Set(view, "slicedBadge", ArtFinder.FindSprite("ui_badge_sliced"));
            Wiring.Set(view, "heatedBadge", ArtFinder.FindSprite("ui_badge_heated"));
            Wiring.Set(view, "inPotBadge", ArtFinder.FindSprite("ui_badge_in_pot"));
            Wiring.Set(view, "brewedBadge", ArtFinder.FindSprite("ui_badge_ok"));
            Wiring.Set(view, "failedBadge", ArtFinder.FindSprite("ui_badge_fail"));
        }

        /// <summary>The bubble by the student's head. Its holder stays active so it can listen while the bubble is hidden.</summary>
        static RectTransform BuildSpeechBubble(RectTransform frame)
        {
            RectTransform holder = UIFactory.NewRect("Speech", frame, 1250f, 900f, 460f, 230f);
            Image bubble = UIFactory.NewImage("Bubble", holder, ArtFinder.FindSprite("ui_speech_bubble"), 230f, 115f, 460f, 230f, false);
            Text text = UIFactory.NewText("Text", bubble.transform, 230f, 130f, 400f, 150f, 26, Ink, TextAnchor.MiddleCenter, FontStyle.Normal);
            bubble.gameObject.SetActive(false);

            var view = holder.gameObject.AddComponent<SpeechBubble>();
            Wiring.Set(view, "bubble", bubble.gameObject);
            Wiring.Set(view, "text", text);
            return holder;
        }

        /// <summary>The recipe book with the journal. Its holder stays active; the open book underneath is shown and hidden.</summary>
        static RectTransform BuildRecipeBook(SceneContext context, RectTransform frame)
        {
            RectTransform holder = UIFactory.NewRect("Recipe Book", frame, 960f, 560f, 1240f, 780f);
            RectTransform openBook = UIFactory.NewRect("Open Book", holder, 620f, 390f, 1240f, 780f);
            var view = context.Add(holder.gameObject.AddComponent<RecipeBookView>());

            Image backdrop = UIFactory.NewImage("Backdrop", openBook, null, 620f, 390f, 8000f, 8000f, true);
            backdrop.color = new Color(0f, 0f, 0f, 0.55f);
            UnityEventTools.AddPersistentListener(UIFactory.NewButton(backdrop, Selectable.Transition.None).onClick, view.Close);

            Image pages = UIFactory.NewImage("Pages", openBook, ArtFinder.FindSprite("ui_intro_panel"), 620f, 390f, 1240f, 780f, true);
            Text title = UIFactory.NewText("Title", pages.transform, 620f, 690f, 1000f, 70f, 46, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.NewImage("Divider", pages.transform, ArtFinder.FindSprite("ui_divider"), 620f, 632f, 640f, 50f, false);
            UIFactory.NewText("Recipe Header", pages.transform, 330f, 585f, 500f, 40f, 28, Gold, TextAnchor.MiddleLeft, FontStyle.Bold).text = "Recipe";
            Text recipe = UIFactory.NewText("Recipe Text", pages.transform, 330f, 330f, 500f, 460f, 24, Cream, TextAnchor.UpperLeft, FontStyle.Normal);
            // the recipe and the level's laws share the page: long ones shrink to fit
            ShrinkToFit(recipe, 15, 24);
            UIFactory.NewText("Journal Header", pages.transform, 910f, 585f, 500f, 40f, 28, Gold, TextAnchor.MiddleLeft, FontStyle.Bold).text = "Journal";
            Text journal = UIFactory.NewText("Journal Text", pages.transform, 910f, 330f, 500f, 460f, 20, Faded, TextAnchor.UpperLeft, FontStyle.Normal);
            journal.verticalOverflow = VerticalWrapMode.Truncate;   // old lines drop off the bottom of the page
            Text hint = UIFactory.NewText("Hint", pages.transform, 620f, 70f, 900f, 36f, 20, HintColor, TextAnchor.MiddleCenter, FontStyle.Italic);
            Image close = UIFactory.NewImage("Close", pages.transform, ArtFinder.FindSprite("ui_badge_fail"), 1158f, 698f, 76f, 76f, true);
            UnityEventTools.AddPersistentListener(UIFactory.NewButton(close, Selectable.Transition.ColorTint).onClick, view.Close);
            Wiring.Set(context.tutorial, "bookCloseButton", close.rectTransform);
            openBook.gameObject.SetActive(false);

            Wiring.Set(view, "openBook", openBook.gameObject);
            Wiring.Set(view, "title", title);
            Wiring.Set(view, "recipeText", recipe);
            Wiring.Set(view, "hint", hint);
            Wiring.Set(holder.gameObject.AddComponent<JournalView>(), "page", journal);
            context.backHandlers.Insert(0, view);
            return holder;
        }

        /// <summary>A dark red plaque with a gold word on it, used as a button.</summary>
        static Button PlaqueButton(string name, Transform parent, string label, float x, float y, float width, float height, int fontSize)
        {
            Image plaque = UIFactory.NewImage(name, parent, ArtFinder.FindSprite("ui_plaque_blank"), x, y, width, height, true);
            plaque.type = Image.Type.Sliced;
            UIFactory.NewText("Label", plaque.transform, width / 2f, height / 2f, width - 40f, height, fontSize, Gold, TextAnchor.MiddleCenter,
                FontStyle.Bold).text = label;
            return UIFactory.NewButton(plaque, Selectable.Transition.ColorTint);
        }

        /// <summary>
        /// Shrinks the text (down to 'min') until it fits its box. The box must not let the text spill out of it,
        /// or Unity never needs to shrink it and wraps it out of the box instead.
        /// </summary>
        static void ShrinkToFit(Text text, int min, int max)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        static Image Sliced(string name, Transform parent, string sprite, float x, float y, float width, float height, bool blocksClicks)
        {
            Image image = UIFactory.NewImage(name, parent, ArtFinder.FindSprite(sprite), x, y, width, height, blocksClicks);
            image.type = Image.Type.Sliced;
            return image;
        }

        /// <summary>Top right: opens the level menu at any time.</summary>
        static Button BuildLevelsButton(RectTransform frame)
        {
            return PlaqueButton("Levels Button", frame, "LEVELS", 1790f, 1036f, 230f, 68f, 28);
        }

        /// <summary>The tutorial's arrow, ring and caption. Covers the frame exactly, so the arrow can work in frame pixels.</summary>
        static void BuildTutorialGuide(SceneContext context, RectTransform frame)
        {
            RectTransform root = UIFactory.NewRect("Tutorial Guide", frame, 960f, 540f, ScreenFitter.DesignWidth, ScreenFitter.DesignHeight);
            Image ring = UIFactory.NewImage("Ring", root, ArtFinder.FindSprite("ui_guide_ring"), 960f, 540f, 200f, 200f, false);
            Image arrow = UIFactory.NewImage("Arrow", root, ArtFinder.FindSprite("ui_guide_arrow"), 960f, 540f, 96f, 120f, false);
            arrow.rectTransform.pivot = new Vector2(0.5f, 10f / 150f);   // the tip of the arrow, 10 px above the image's bottom
            Image box = Sliced("Caption", root, "ui_name_panel", 960f, 540f, 480f, 100f, false);
            Text caption = UIFactory.NewText("Text", box.transform, 240f, 50f, 430f, 80f, 27, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShrinkToFit(caption, 18, 28);

            var guide = context.Add(root.gameObject.AddComponent<GuideArrow>());
            Wiring.Set(guide, "frame", frame);
            Wiring.Set(guide, "arrow", arrow.rectTransform);
            Wiring.Set(guide, "ring", ring.rectTransform);
            Wiring.Set(guide, "captionBox", box.rectTransform);
            Wiring.Set(guide, "caption", caption);
        }

        /// <summary>"Level complete!" with REPLAY, LEVELS and NEXT LEVEL. Its holder stays active; the panel is shown and hidden.</summary>
        static LevelCompleteView BuildLevelComplete(RectTransform frame)
        {
            RectTransform holder = UIFactory.NewRect("Level Complete", frame, 960f, 540f, ScreenFitter.DesignWidth, ScreenFitter.DesignHeight);
            RectTransform panel = UIFactory.NewRect("Panel", holder, 960f, 540f, ScreenFitter.DesignWidth, ScreenFitter.DesignHeight);
            UIFactory.NewImage("Backdrop", panel, null, 960f, 540f, 8000f, 8000f, true).color = new Color(0f, 0f, 0f, 0.6f);
            Sliced("Window", panel, "ui_intro_panel", 960f, 560f, 900f, 520f, true);
            UIFactory.NewImage("Tick", panel, ArtFinder.FindSprite("ui_badge_ok"), 960f, 815f, 100f, 100f, false);
            Text title = UIFactory.NewText("Title", panel, 960f, 720f, 820f, 70f, 44, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShrinkToFit(title, 26, 44);
            Text message = UIFactory.NewText("Message", panel, 960f, 610f, 760f, 110f, 28, Cream, TextAnchor.MiddleCenter, FontStyle.Normal);
            Button replay = PlaqueButton("Replay", panel, "REPLAY", 690f, 420f, 250f, 76f, 26);
            Button levels = PlaqueButton("Levels", panel, "LEVELS", 960f, 420f, 250f, 76f, 26);
            Button next = PlaqueButton("Next", panel, "NEXT LEVEL", 1230f, 420f, 250f, 76f, 26);

            var view = holder.gameObject.AddComponent<LevelCompleteView>();
            Wiring.Set(view, "panel", panel.gameObject);
            Wiring.Set(view, "title", title);
            Wiring.Set(view, "message", message);
            Wiring.Set(view, "nextButton", next);
            Wiring.Set(view, "replayButton", replay);
            Wiring.Set(view, "menuButton", levels);
            panel.gameObject.SetActive(false);
            return view;
        }

        /// <summary>
        /// The level menu: the title, one button per level, the live event's slot (moonlit, a little apart from the
        /// levels) and RESUME. Opens when the game starts.
        /// </summary>
        static LevelMenuView BuildLevelMenu(RectTransform frame)
        {
            const int slots = 4;
            RectTransform holder = UIFactory.NewRect("Level Menu", frame, 960f, 540f, ScreenFitter.DesignWidth, ScreenFitter.DesignHeight);
            RectTransform menu = UIFactory.NewRect("Menu", holder, 960f, 540f, ScreenFitter.DesignWidth, ScreenFitter.DesignHeight);
            UIFactory.NewImage("Backdrop", menu, null, 960f, 540f, 8000f, 8000f, true).color = new Color(0f, 0f, 0f, 0.75f);
            Sliced("Window", menu, "ui_intro_panel", 960f, 520f, 1100f, 960f, true);
            UIFactory.NewImage("Title", menu, ArtFinder.FindSprite("ui_title_en"), 960f, 995f, 800f, 138f, false).preserveAspect = true;
            UIFactory.NewText("Choose", menu, 960f, 890f, 800f, 50f, 34, Gold, TextAnchor.MiddleCenter, FontStyle.Bold).text = "Choose a level";

            var buttons = new LevelButtonView[slots];
            for (int i = 0; i < slots; i++) buttons[i] = BuildLevelButton(menu, "Level " + (i + 1), 790f - i * 128f);
            LevelButtonView liveEvent = BuildLevelButton(menu, "Live Event", 255f);
            liveEvent.GetComponent<Image>().color = new Color(0.8f, 0.78f, 1f);
            Button resume = PlaqueButton("Resume", menu, "RESUME", 960f, 118f, 300f, 70f, 30);

            var view = holder.gameObject.AddComponent<LevelMenuView>();
            Wiring.Set(view, "menu", menu.gameObject);
            Wiring.SetArray(view, "buttons", buttons);
            Wiring.Set(view, "eventButton", liveEvent);
            Wiring.Set(view, "resumeButton", resume.gameObject);
            UnityEventTools.AddPersistentListener(resume.onClick, view.Close);
            return view;
        }

        static LevelButtonView BuildLevelButton(Transform menu, string name, float y)
        {
            const float width = 780f;
            const float height = 118f;
            Image plate = Sliced(name, menu, "ui_name_panel", 960f, y, width, height, true);
            Button button = UIFactory.NewButton(plate, Selectable.Transition.ColorTint);
            // 40 high: one line of 32 fits, two lines don't - so a long name shrinks instead of wrapping onto the details
            Text title = UIFactory.NewText("Title", plate.transform, 350f, 76f, 600f, 40f, 32, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            ShrinkToFit(title, 18, 32);
            Text details = UIFactory.NewText("Details", plate.transform, 350f, 38f, 600f, 30f, 22, InkFaded, TextAnchor.MiddleLeft, FontStyle.Normal);
            ShrinkToFit(details, 14, 22);
            Image tick = UIFactory.NewImage("Done", plate.transform, ArtFinder.FindSprite("ui_badge_ok"), width - 78f, height / 2f, 64f, 64f, false);
            tick.enabled = false;

            var view = plate.gameObject.AddComponent<LevelButtonView>();
            Wiring.Set(view, "button", button);
            Wiring.Set(view, "title", title);
            Wiring.Set(view, "details", details);
            Wiring.Set(view, "completedTick", tick);
            return view;
        }
    }
}