using System;
using RenkYolu.Campaign;
using UnityEngine;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private Vector2 perch;
        private float bounce;
        private float extraHeight;
        private float nextDayCheck;
        private RoadPet companion;

        private void ShowHome()
        {
            NewPage("Home");
            homeDirty = false;
            Application.targetFrameRate = 30;
            phase = Phase.Home;
            reserveBanner = CanReserveBanner;
            FitCanvas(false);
            RefreshDay();
            float top = -extraHeight;
            float art = 548 + extraHeight * 1.67f;
            float y = 460 + extraHeight * .68f;
            theme.Scenery(page, top - 8, art, false);
            Color glass = new Color(.04f, .07f, .22f, .73f);
            Counter(18, 105, "star", RoadTheme.Amber, progress.TotalStars);
            Counter(129, 105, "gem", RoadTheme.Mint, progress.TotalShards);
            Button purse = theme.Button(page, "", 240, top + 18, 131, 46, glass, RoadTheme.Amber, ShowShop);
            purse.name = T("Coins", "Монеты", "Münzen", "Monedas", "Altın");
            Balance((RectTransform)purse.transform, 10, 8, 113);
            if (progress.memoryBonus)
            {
                theme.Box(page, "Memory bonus", 24, top + 79, 64, 36, glass, 18);
                Label(page, T("+5s", "+5 с", "+5s", "+5 s", "+5 sn"), 24, top + 79, 64, 36, 17, RoadTheme.Mint, theme.Bold, TextAnchor.MiddleCenter);
            }
            Button help = theme.Button(page, "?", 395, top + 15, 54, 52, glass, RoadTheme.Cream, ShowTutorial);
            help.name = T("How to Play", "Как играть", "Spielanleitung", "Cómo jugar", "Nasıl oynanır?");
            Button settings = theme.Button(page, "", 460, top + 15, 54, 52, glass, RoadTheme.Cream, ShowSettings, "gear");
            settings.name = T("Settings", "Настройки", "Einstellungen", "Ajustes", "Ayarlar");

            float titleY = top + 74 + extraHeight * .22f;
            Logo("Huehop", titleY, 75, 94, RoadTheme.Cream);
            if (InDemo)
            {
                theme.Button(page, ExitDemoLabel, 153, titleY + 98, 234, 50,
                    RoadTheme.Amber, RoadTheme.Ink, ExitDemo);
            }
            else
            {
                Logo("A T L A S", titleY + 92, 30, 37, RoadTheme.Amber);
                theme.Icon(page, "spark", 164, titleY + 101, 18, RoadTheme.Amber);
                theme.Icon(page, "spark", 358, titleY + 101, 18, RoadTheme.Amber);
            }
            float cubeSize = 105 + extraHeight * .13f;
            perch = new Vector2(270 - art * .011f, top - 8 + art * .688f - cubeSize * .38f);
            RectTransform animated = RoadTheme.Place(page, "Animated cube", 0, 0, Width, Height);
            animated.gameObject.AddComponent<Canvas>();
            menuCube = new RoadCube(theme, animated, cubeSize, progress.cube, Wearing(WearSlot.Outfit), Wearing(WearSlot.Accessory));
            companion = Companion(animated, cubeSize * .54f);
            bounce = 0;
            AnimateHome();
            Button pet = theme.Button(page, "", perch.x - 68, perch.y - 100, 136, 150,
                Color.clear, Color.clear, () => { bounce = .52f; sounds.Hop(); });
            pet.name = "Hop";

            RoadStarGoal goal = progress.StarGoal;
            int chapter = (ContinueAt - 1) / RoadStarGoal.ChapterSize;
            int completed = (ContinueAt - 1) % RoadStarGoal.ChapterSize + (goal.Blocked ? 1 : 0);
            float inset = goal.Active ? 49 : 0;
            RectTransform panel = theme.Box(page, "Journey", 27, y - inset, 486, 153 + inset, RoadTheme.Panel, 28).rectTransform;
            Label(panel, ChapterTitle(chapter), 23, 11, 346, 29, 20, RoadTheme.Cream, theme.Bold);
            Label(panel, completed + " / " + RoadStarGoal.ChapterSize, 365, 11, 98, 29, 18, RoadTheme.Muted, theme.Bold, TextAnchor.MiddleRight);
            for (int i = 0; i < RoadStarGoal.ChapterSize; i++)
                theme.Box(panel, "Progress", 24 + i * 36.9f, 47, 32, 6,
                    i < completed ? RoadTheme.Mint : i == completed ? RoadTheme.Amber : RoadTheme.Rim, 3);

            if (goal.Active)
                DrawStarGoal(panel, goal, 16, 63, 454);
            string action = goal.Blocked ? ChooseLevelLabel : ContinueAt == 1 ? T("Play", "Играть", "Spielen", "Jugar", "Oyna") : T("Continue to Level ", "Продолжить с уровня ", "Weiter mit Level ", "Ir al nivel ", "Devam et  ·  Bölüm ") + Format(ContinueAt);
            Button play = theme.Primary(panel, action, 14, 68 + inset, 458, 66, () =>
            {
                if (goal.Blocked) ShowLevels(-1);
                else StartLevel(ContinueAt);
            }, goal.Blocked ? "list" : "play");
            if (ContinueAt == 1)
                play.GetComponentInChildren<Text>().resizeTextMaxSize = 29;

            float modeY = y + 170 + extraHeight * .08f;
            ModeButton(27, modeY, T("Daily Trail", "Тропа дня", "Tagespfad", "Ruta diaria", "Günlük rota"), "sun", RoadTheme.Amber,
                progress.journal.stars > 0 ? T("Best  ", "Рекорд  ", "Rekord  ", "Récord  ", "Rekor  ") + Format(progress.journal.best) :
                T("New puzzle", "Новая задача", "Neues Rätsel", "Nuevo reto", "Yeni bulmaca"), ShowDaily);
            ModeButton(193, modeY, T("Practice", "Тренировка", "Üben", "Práctica", "Alıştırma"), "infinity", RoadTheme.Sky,
                T("No timer", "Без таймера", "Ohne Zeitlimit", "Sin reloj", "Süresiz"), ShowPractice);
            ModeButton(359, modeY, JuniorTitle, "star", RoadTheme.Mint,
                T("Match shapes", "Найди фигуры", "Formen finden", "Une figuras", "Şekilleri eşleştir"), ShowJunior);

            float bottom = 772 + extraHeight;
            theme.Box(page, "Divider", 36, bottom - 7, 468, 1, RoadTheme.Rim, 0);
            Navigation(10, T("Levels", "Уровни", "Level", "Niveles", "Bölümler"), "flag", RoadTheme.Mint, () => ShowLevels(-1));
            Navigation(140, T("Quests", "Задания", "Aufgaben", "Misiones", "Görevler"), "list", RoadTheme.Amber, ShowQuests);
            Navigation(270, T("Cubes", "Кубы", "Würfel", "Cubos", "Küpler"), "cube", RoadTheme.Lilac, ShowCubes);
            Navigation(400, T("Shop", "Магазин", "Shop", "Tienda", "Mağaza"), "crown", RoadTheme.Pink, ShowShop);
            if (progress.journal.Completed < 3)
                theme.Box(page, "Quest status", 224, bottom + 14, 10, 10, RoadTheme.Pink, 5);

            void Counter(int x, int w, string icon, Color accent, long value)
            {
                theme.Box(page, icon, x, top + 18, w, 46, glass, 23);
                theme.Icon(page, icon, x + 12, top + 27, 28, accent);
                FitNumber(Label(page, Format(value), x + 47, top + 20, w - 57, 42, 21,
                    RoadTheme.Cream, theme.Display), 13);
            }

            void Logo(string text, float position, int size, float height, Color color)
            {
                Text word = Label(page, text, 16, position, 508, height, size, color, theme.Display, TextAnchor.MiddleCenter);
                var shadow = word.gameObject.AddComponent<Shadow>();
                shadow.effectDistance = new Vector2(0, -size * .07f);
                shadow.effectColor = new Color(.07f, .09f, .28f, .88f);
                var outline = word.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.09f, .10f, .32f, .8f);
                outline.effectDistance = new Vector2(1.6f, 1.6f);
            }

            void Navigation(int x, string title, string icon, Color accent, Action show)
            {
                Button button = theme.Button(page, "", x, bottom + 3, 130, 102, Color.clear, RoadTheme.Cream, show);
                button.name = title;
                RectTransform box = (RectTransform)button.transform;
                if (icon == "cube")
                    new RoadCube(theme, box, 31, progress.cube).Draw(new Vector2(65, 41), 0, 0, -5, CubeColors[progress.cube]);
                else
                    theme.Icon(box, icon, 44, 14, 42, accent);
                Label(box, title, 0, 60, 130, 30, 20, RoadTheme.Cream, theme.Bold, TextAnchor.MiddleCenter);
            }
        }

        private string ChooseLevelLabel => T("Choose a level", "Выбрать уровень", "Level wählen", "Elegir nivel", "Bölüm seç");

        private void DrawStarGoal(RectTransform parent, RoadStarGoal goal, float x, float y, float width)
        {
            bool met = goal.Missing == 0;
            Color accent = met ? RoadTheme.Mint : RoadTheme.Amber;
            RectTransform strip = theme.Box(parent, "Star goal", x, y, width, 43, RoadTheme.Background, 16).rectTransform;
            theme.Icon(strip, "star", 11, 9, 25, RoadTheme.Amber);
            Label(strip, goal.Stars + " / " + goal.Required, 41, 1, 78, 40, 17, accent, theme.Display);
            theme.Box(strip, "Divider", 121, 10, 2, 23, RoadTheme.Rim, 1);
            string message = goal.Blocked
                ? T("Stars needed for Level {0} · {1}", "До уровня {0} не хватает звёзд · {1}",
                    "Fehlende Sterne für Level {0} · {1}", "Faltan {1} para el nivel {0}", "Bölüm {0} için {1} yıldız daha")
                : goal.ClearedLast
                    ? T("Level {0} unlocked!", "Уровень {0} открыт!", "Level {0} freigeschaltet!", "¡Nivel {0} desbloqueado!", "Bölüm {0} açıldı!")
                    : met ? T("Star goal reached!", "Звёзды собраны!", "Sternziel erreicht!", "¡Meta de estrellas lograda!", "Yıldız hedefi tamam!")
                    : T("Goal for Level {0}", "Цель для уровня {0}", "Ziel für Level {0}", "Objetivo del nivel {0}", "Bölüm {0} için yıldız hedefi");
            FitNumber(Label(strip, string.Format(message, Format(goal.Last + 1), goal.Missing),
                134, 2, width - (met ? 177 : 146), 39, 17, met ? accent : RoadTheme.Cream, theme.Bold,
                TextAnchor.MiddleCenter), 12);
            if (met) theme.Icon(strip, "check", width - 34, 10, 23, accent);
        }

        private void AnimateHome()
        {
            bounce = Mathf.Max(0, bounce - Time.unscaledDeltaTime);
            float wave = Mathf.Sin(Time.unscaledTime * 2.8f);
            float hop = Mathf.Sin(bounce * Mathf.PI / .52f);
            companion?.Show(perch + new Vector2(103, -26 - hop * 22), Time.unscaledTime);
            menuCube.Draw(perch, 7 + Mathf.Abs(wave) * 12 + hop * 47, -.028f * wave - .08f * hop,
                wave * 5 + hop * 17, CubeColors[progress.cube], hop > .35f);
        }

        private void ModeButton(float x, float y, string title, string icon, Color accent, string note, Action open)
        {
            Button button = theme.Button(page, "", x, y, 154, 115, RoadTheme.Raised, accent, open);
            button.name = title;
            RectTransform card = (RectTransform)button.transform;
            theme.Icon(card, icon, 60, 10, 34, accent);
            FitNumber(Label(card, title, 5, 45, 144, 34, 21, RoadTheme.Cream, theme.Display,
                TextAnchor.MiddleCenter), 15);
            FitNumber(Label(card, note, 6, 79, 142, 26, 16, accent, theme.Bold, TextAnchor.MiddleCenter), 12);
        }

        private string ChapterTitle(int chapter) => (chapter % 6) switch
        {
            0 => T("Moonlit Grove", "Лунная роща", "Mondlichthain", "Bosque lunar", "Ay Işığı Korusu"),
            1 => T("Crystal Coast", "Хрустальный берег", "Kristallküste", "Costa de cristal", "Kristal Sahil"),
            2 => T("Cloud Gardens", "Облачные сады", "Wolkengärten", "Jardines de nubes", "Bulut Bahçeleri"),
            3 => T("Ember Peaks", "Огненные пики", "Glutgipfel", "Cumbres de fuego", "Köz Tepeleri"),
            4 => T("Aurora Falls", "Сияющий водопад", "Polarlichtfälle", "Cascadas de aurora", "Kutup Işığı Şelalesi"),
            _ => T("Star Observatory", "Обсерватория", "Sternwarte", "Observatorio estelar", "Yıldız Gözlemevi")
        };

        private void RefreshDay()
        {
            if (progress.OpenDay(RoadJournal.Today))
                SaveProgress();
            nextDayCheck = Time.unscaledTime + 2;
        }
    }
}
