using System;
using RenkYolu.Campaign;
using UnityEngine;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private string CubeName(int style) => style switch
        {
            1 => T("Mischief", "Проказник"),
            2 => T("Starlight", "Звёздный"),
            3 => T("Fluffy", "Пушистик"),
            4 => T("Orbit", "Орбита"),
            5 => T("Ribbon", "Бантик"),
            6 => T("Shades", "Стиляга"),
            7 => T("Scout", "Следопыт"),
            8 => T("Panda", "Панда"),
            9 => T("Magician", "Фокусник"),
            10 => T("Nova", "Нова"),
            11 => T("Royal", "Монарх"),
            _ => T("Classic", "Классика")
        };
        private static readonly Color[] CubeColors =
        {
            RoadTheme.Amber, RoadTheme.Mint, RoadTheme.Hex(0xCDB2FD), RoadTheme.Pink,
            RoadTheme.Hex(0x81CAFF), RoadTheme.Hex(0xFFEDBA), RoadTheme.Hex(0xFF9773), RoadTheme.Hex(0xB4DE62),
            RoadTheme.Cream, RoadTheme.Hex(0xD6AAFF), RoadTheme.Hex(0x60DBE6), RoadTheme.Hex(0xFF8BB0)
        };

        private void ShowSettings()
        {
            string title = T("Settings", "Настройки");
            RectTransform card = OpenModal(title, 418);
            Label(card, title, 27, 24, 350, 53, 42, RoadTheme.Cream, theme.Display);
            Label(card, T("Interface language", "Язык интерфейса"), 28, 99, 411, 35, 22, RoadTheme.Muted, theme.Bold);
            LanguageOption(RoadLanguage.English, "English", 147);
            LanguageOption(RoadLanguage.Russian, "Русский", 214);
            UpdateSoundButton(card, 28, 330, 412);

            void LanguageOption(RoadLanguage option, string name, float y)
            {
                bool selected = option == language;
                Button button = theme.Button(card, name, 28, y, 412, 56,
                    selected ? RoadTheme.Mint : RoadTheme.Raised, selected ? RoadTheme.Ink : RoadTheme.Cream, () =>
                    {
                        if (option == language)
                            return;

                        RoadLocale.Save(option);
                        UseLanguage(option);
                        ShowHome();
                        ShowSettings();
                    });
                if (selected)
                    theme.Icon((RectTransform)button.transform, "diamond", 378, 18, 20, RoadTheme.Ink);
            }
        }

        private void ShowTutorial()
        {
            string title = T("How to Play", "Как играть");
            RectTransform card = OpenModal(title, 585);
            Label(card, title, 27, 23, 350, 48, 39, RoadTheme.Cream, theme.Display);
            TutorialRow(card, 90, "01", T("Memorize", "Запомни"), T("Study the colors and tile values.", "Запомни цвета и значения клеток."), RoadTheme.Amber);
            TutorialRow(card, 181, "02", T("Draw a route", "Нарисуй маршрут"),
                T("Start at the bottom left. Drag across neighboring tiles, horizontally or vertically.",
                    "Начни снизу слева. Веди пальцем по соседним клеткам по горизонтали или вертикали."), RoadTheme.Mint);
            TutorialRow(card, 288, "03", T("Match your color", "Финишируй на своём цвете"),
                T("Finish on your starting color to win. Each tile of that color doubles your score.",
                    "Закончи на клетке цвета старта. Каждая клетка этого цвета удваивает счёт."),
                RoadTheme.Pink);
            theme.Icon(card, "diamond", 32, 436, 28, RoadTheme.Mint);
            Label(card, T("Collect crystals from marked tiles to unlock cubes.", "Собирай кристаллы на отмеченных клетках, чтобы открыть новые кубы."),
                76, 416, 367, 62, 20, RoadTheme.Muted, theme.Body);
            theme.Button(card, phase == Phase.Memorizing ? T("Ready", "Начать") : T("Got It", "Понятно"), 27, 496, 414, 60,
                RoadTheme.Mint, RoadTheme.Ink, CloseModal);
        }

        private void TutorialRow(RectTransform parent, float y, string number, string title, string description, Color accent)
        {
            Image badge = theme.Box(parent, title, 27, y + 5, 49, 48, accent, 13);
            Label(badge.rectTransform, number, 0, 0, 49, 48, 19, RoadTheme.Ink, theme.Display, TextAnchor.MiddleCenter);
            Label(parent, title, 89, y, 348, 31, 23, RoadTheme.Cream, theme.Display);
            Label(parent, description, 89, y + 31, 348, 68, 19, RoadTheme.Muted, theme.Body, TextAnchor.UpperLeft);
        }

        private void ShowPause()
        {
            if (phase == Phase.Home || phase == Phase.Result)
                return;

            string title = T("Paused", "Пауза");
            RectTransform card = OpenModal(title, 437);
            Label(card, title, 28, 25, 350, 51, 41, RoadTheme.Cream, theme.Display);
            Label(card, RoundTitle, 30, 79, 410, 32, 20, RoadTheme.Muted, theme.Body);
            theme.Button(card, T("Resume", "Продолжить"), 28, 126, 412, 62, RoadTheme.Mint, RoadTheme.Ink, CloseModal);
            theme.Button(card, T("Restart Level", "Начать заново"), 28, 202, 412, 54, RoadTheme.Raised,
                RoadTheme.Cream, Restart);
            theme.Button(card, T("Main Menu", "Главное меню"), 28, 268, 412, 54, RoadTheme.Raised, RoadTheme.Cream, ShowHome);
            UpdateSoundButton(card, 28, 344, 412);
        }

        private void UpdateSoundButton(RectTransform parent, float x, float y, float width)
        {
            Button button = theme.Button(parent, SoundLabel(), x, y, width, 48, RoadTheme.Panel, RoadTheme.Muted, null);
            Text label = button.GetComponentInChildren<Text>();
            button.onClick.AddListener(() =>
            {
                progress.muted = !progress.muted;
                sounds.Muted = progress.muted;
                label.text = SoundLabel();
                SaveProgress();
                sounds.Select();
            });
        }

        private string SoundLabel() => progress.muted ? T("Sound Off", "Звук выключен") : T("Sound On", "Звук включён");

        private void ShowLevels(int batch)
        {
            int lastBatch = (progress.unlocked - 1) / 12;
            if (batch < 0)
                batch = lastBatch;
            int visibleLastBatch = Mathf.Min(lastBatch + 1, (int.MaxValue - 1) / 12);
            batch = Mathf.Clamp(batch, 0, visibleLastBatch);
            string title = T("Levels", "Уровни");
            RectTransform card = OpenModal(title, 682);
            Label(card, title, 25, 27, 360, 53, 43, RoadTheme.Cream, theme.Display);
            long first = (long)batch * 12 + 1;
            Label(card, Format(first) + "–" + Format(first + 11), 28, 84, 380, 28, 19, RoadTheme.Muted, theme.Body);

            for (int index = 0; index < 12; index++)
            {
                long position = first + index;
                int number = (int)Math.Min(position, int.MaxValue);
                bool active = position <= progress.unlocked;
                bool current = position == progress.unlocked;
                RoadLevelRecord record = active ? progress.Find(number) : null;
                float x = 25 + index % 3 * 143;
                float y = 128 + index / 3 * 105;
                Button tile = theme.Button(card, "", x, y, 131, 92,
                    current ? RoadTheme.Mint : RoadTheme.Raised, RoadTheme.Ink, () => StartLevel(number));
                tile.interactable = active;
                RectTransform box = (RectTransform)tile.transform;
                Label(box, Format(position), 3, 9, 125, 39, 29,
                    current ? RoadTheme.Ink : active ? RoadTheme.Cream : RoadTheme.Muted, theme.Display, TextAnchor.MiddleCenter);
                if (record != null)
                    DrawStars(box, 30, 53, 23, record.stars);
                else
                    Label(box, active ? T("Up next", "Следующий") : T("Locked", "Закрыто"), 0, 49, 131, 30, 15,
                        current ? RoadTheme.Ink : RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter);
            }

            Button previous = theme.Button(card, T("Previous", "Назад"), 25, 581, 196, 59, RoadTheme.Raised,
                RoadTheme.Cream, () => ShowLevels(batch - 1), "left");
            Button next = theme.Button(card, T("Next", "Далее"), 247, 581, 196, 59, RoadTheme.Raised,
                RoadTheme.Cream, () => ShowLevels(batch + 1), "right");
            previous.interactable = batch > 0;
            next.interactable = batch < visibleLastBatch;
        }

        private void ShowCubes() => ShowCollection(progress.cube / 6);

        private void ShowCollection(int batch)
        {
            string title = T("Cubes", "Кубы");
            RectTransform card = OpenModal(title, 712);
            Label(card, title, 25, 24, 360, 52, 40, RoadTheme.Cream, theme.Display);
            theme.Icon(card, "diamond", 26, 89, 22, RoadTheme.Mint);
            int available = progress.AvailableCubes;
            int crystals = progress.TotalShards;
            Label(card, CrystalCount(crystals), 54, 84, 235, 31, 19, RoadTheme.Mint, theme.Bold);
            Label(card, available + " / " + RoadProgress.CubeCount, 309, 84, 128, 31, 19, RoadTheme.Muted,
                theme.Bold, TextAnchor.MiddleRight);
            for (int index = 0; index < 6; index++)
            {
                int style = 6 * batch + index;
                bool owned = style < available;
                bool selected = style == progress.cube;
                float x = 21 + index % 3 * 144;
                float y = 135 + index / 3 * 181;
                Button picker = theme.Button(card, "", x, y, 136, 173,
                    selected ? RoadTheme.Hex(0x365764) : RoadTheme.Raised, RoadTheme.Cream, () =>
                    {
                        progress.cube = style;
                        sounds.Select();
                        SaveProgress();
                        ShowHome();
                        ShowCollection(batch);
                    });
                picker.interactable = owned;
                RectTransform box = (RectTransform)picker.transform;
                new RoadCube(theme, box, 62, style).Draw(new Vector2(68, 74), 0, 0, 0, CubeColors[style]);
                Label(box, CubeName(style), 2, 107, 132, 26, 19, RoadTheme.Cream, theme.Display, TextAnchor.MiddleCenter);
                string note = selected ? T("Selected", "Выбран") : owned ? T("Select", "Выбрать") : Format(RoadProgress.CubeCost(style));
                if (!owned)
                    theme.Icon(box, "diamond", 31, 139, 18, RoadTheme.Mint);
                Label(box, note, owned ? 0 : 12, 134, 136, 26, 17, selected ? RoadTheme.Mint : RoadTheme.Muted,
                    theme.Bold, TextAnchor.MiddleCenter);
            }

            string next = available < RoadProgress.CubeCount
                ? CubeName(available) + "   " + Format(crystals) + " / " + Format(RoadProgress.CubeCost(available))
                : T("Collection complete!", "Коллекция собрана!");
            Label(card, next, 22, 515, 424, 30, 20, RoadTheme.Cream, theme.Bold, TextAnchor.MiddleCenter);
            theme.Box(card, "Track", 30, 557, 408, 9, RoadTheme.Rim, 5);
            float fill = available == RoadProgress.CubeCount ? 1 : (float)crystals / RoadProgress.CubeCost(available);
            if (fill > 0)
                theme.Box(card, "Unlocked", 30, 557, 408 * fill, 9, RoadTheme.Mint, 5);
            theme.Button(card, T("Previous", "Назад"), 22, 611, 205, 62, RoadTheme.Raised, RoadTheme.Cream,
                () => ShowCollection(batch - 1), "left").interactable = batch > 0;
            theme.Button(card, T("Next", "Далее"), 241, 611, 205, 62, RoadTheme.Raised, RoadTheme.Cream,
                () => ShowCollection(batch + 1), "right").interactable = (batch + 1) * 6 < RoadProgress.CubeCount;
        }

        private void ShowResult(RoadRun run)
        {
            phase = Phase.Result;
            pointer = NoPointer;
            peekRemaining = 0;
            UpdateButtons();
            boardView.RevealAll();
            boardView.DrawPath(Array.Empty<int>());
            int stars = run.Won ? Level.Stars(run.Score) : 0;
            int number = Difficulty.Level;
            int before = progress.TotalShards;
            int owned = progress.AvailableCubes;
            int quests = progress.journal.Completed;
            bool daily = CurrentRound.Mode == RoadMode.Daily;
            RoadLevelRecord prior = !daily && !IsPractice ? progress.Find(number) : null;
            bool best = run.Won && !IsPractice && (daily ? run.Score > progress.journal.best :
                prior == null || run.Score > prior.best);
            if (run.Won && !IsPractice)
            {
                progress.Complete(CurrentRound, run, peeked);
                SaveProgress();
            }

            int earned = progress.TotalShards - before;
            sounds.Result(run.Won);
            RectTransform card = OpenModal("Result", 690, false);
            string heading = !run.Won ? T("Try again", "Попробуй снова") :
                daily ? T("Trail complete!", "Тропа пройдена!") : IsPractice ? T("Nice route!", "Отличный путь!") :
                T("Level complete!", "Уровень пройден!");
            Label(card, RoundTitle, 20, 21, 428, 27, 18, RoadTheme.Sky, theme.Bold, TextAnchor.MiddleCenter);
            FitNumber(Label(card, heading, 12, 52, 444, 56, 39, RoadTheme.Cream, theme.Display, TextAnchor.MiddleCenter), 26);
            if (!run.Won)
                Label(card, FailureText(run.Failure), 26, 114, 416, 84, 20, RoadTheme.Pink, theme.Bold, TextAnchor.MiddleCenter);
            else if (IsPractice)
                theme.Icon(card, "infinity", 196, 115, 76, RoadTheme.Sky);
            else
                DrawStars(card, 128, 113, 67, stars);

            RectTransform stats = theme.Box(card, "Scores", 26, 208, 416, 111, RoadTheme.Background, 20).rectTransform;
            ResultStat(stats, best ? T("NEW BEST", "РЕКОРД") : T("SCORE", "ОЧКИ"), Format(run.Score), 4, 200, RoadTheme.Cream);
            theme.Box(stats, "Divider", 207, 19, 2, 73, RoadTheme.Rim, 1);
            ResultStat(stats, T("MAXIMUM", "МАКСИМУМ"), Format(Level.Solution.Maximum), 213, 198, RoadTheme.Amber);

            if (IsPractice)
                Label(card, T("Try another route or play a new board.", "Попробуй другой маршрут или новое поле."),
                    24, 329, 420, 70, 19, RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter);
            else
            {
                string note = run.Won && stars == 3 ? T("All three stars!", "Все три звезды!") :
                    (stars < 2 ? T("2 stars at  ", "2 звезды за  ") + Format(Level.TwoStarScore) + "     " : "") +
                    T("3 stars at  ", "3 звезды за  ") + Format(Level.ThreeStarScore);
                FitNumber(Label(card, note, 18, 330, 432, 37, 18, RoadTheme.Amber, theme.Bold, TextAnchor.MiddleCenter), 13);
                string info = !run.Won ? T("Review the board and try a new route.", "Изучи поле и попробуй другой путь.") :
                    owned < progress.AvailableCubes ? T("New cube!  ", "Новый куб!  ") + CubeName(progress.AvailableCubes - 1) :
                    quests < progress.journal.Completed ? T("Quest complete!", "Задание выполнено!") :
                    earned > 0 ? T("Collected", "Собрано") : T("Best score saved", "Рекорд сохранён");
                if (earned > 0)
                    info += "   +" + CrystalCount(earned);
                FitNumber(Label(card, info, 18, 374, 432, 34, 19, RoadTheme.Mint, theme.Bold, TextAnchor.MiddleCenter), 13);
            }

            bool next = run.Won && !daily && (IsPractice || number < int.MaxValue);
            string action = next ? IsPractice ? T("New board", "Новое поле") : T("Next Level", "Следующий уровень")
                : run.Won ? T("Replay", "Переиграть") : T("Try Again", "Попробовать снова");
            theme.Primary(card, action, 27, 432, 414, 66, () =>
            {
                if (!next)
                    Restart();
                else if (IsPractice)
                    StartPractice(Board.Size);
                else
                    StartLevel(number + 1);
            }, next ? "right" : "undo");
            if (next)
                theme.Button(card, T("Replay", "Переиграть"), 27, 526, 201, 55, RoadTheme.Raised, RoadTheme.Cream, Restart);
            theme.Button(card, T("Main Menu", "Главное меню"), next ? 240 : 27, 526, next ? 201 : 414, 55,
                RoadTheme.Raised, RoadTheme.Cream, ShowHome);
            theme.Button(card, T("Review route", "Разбор пути"), 27, 601, 414, 57, RoadTheme.Panel, RoadTheme.Sky, Review);
        }

        private void Review()
        {
            modal.gameObject.SetActive(false);
            boardView.DrawPath(route);
            phaseTitle.text = T("Your route", "Твой маршрут");
            phaseNote.text = T("Each match doubles your score.", "Совпадение цвета удваивает счёт.");
            countdown.text = "";
            timerFill.gameObject.SetActive(false);
            drawNote.text = T("Start and finish on the same color.", "Цвет старта и финиша должен совпадать.");
            Button back = theme.Button(page, T("Back to results", "К результатам"), 32, 819 + extraHeight * .58f,
                476, 61, RoadTheme.Mint, RoadTheme.Ink, null, "left");
            back.onClick.AddListener(() =>
            {
                modal.gameObject.SetActive(true);
                back.gameObject.SetActive(false);
                Destroy(back.gameObject);
            });
        }

        private void ResultStat(RectTransform parent, string name, string number, int x, int width, Color accent)
        {
            Label(parent, name, x, 18, width, 24, 15, RoadTheme.Muted, theme.Bold, TextAnchor.MiddleCenter);
            Text text = Label(parent, number, x, 47, width, 49, 32, accent, theme.Display, TextAnchor.MiddleCenter);
            FitNumber(text, 16);
        }

        private void DrawStars(RectTransform parent, float x, float y, float size, int filled)
        {
            for (int i = 0; i < 3; i++)
                theme.Icon(parent, "star", x + i * (size + 5), y, size, i < filled ? RoadTheme.Amber : RoadTheme.Rim);
        }

        private string CrystalCount(int count)
        {
            string noun = "crystals";
            if (language == RoadLanguage.Russian)
            {
                int ones = count % 10;
                int lastTwo = count % 100;
                noun = lastTwo is >= 11 and <= 14 ? "кристаллов" :
                    ones == 1 ? "кристалл" : ones is >= 2 and <= 4 ? "кристалла" : "кристаллов";
            }
            else if (count == 1)
                noun = "crystal";

            return Format(count) + " " + noun;
        }

        private string FailureText(RoadFailure failure) => failure switch
        {
            RoadFailure.InvalidPath => T("Time's up.", "Время вышло."),
            RoadFailure.MissedBeacon => T("Light every gold sun before finishing.", "Зажги все золотые солнца до финиша."),
            RoadFailure.WrongColor => T("The cube finished on the wrong color.", "Куб финишировал на клетке другого цвета."),
            RoadFailure.ObstacleFinish => T("The cube stopped on an obstacle.", "Куб остановился на препятствии."),
            RoadFailure.LauncherOffBoard => T("The launcher sent the cube off the board.", "Стрелка перебросила куб за пределы поля."),
            RoadFailure.LauncherBlocked => T("The launcher's landing tile was blocked.", "Клетка приземления была заблокирована."),
            RoadFailure.LauncherMissedPath => T("The launcher's landing tile was outside your route.", "Клетка приземления не входила в маршрут."),
            RoadFailure.LauncherRevisit => T("The launcher sent the cube to a tile it had already visited.", "Стрелка вернула куб на уже пройденную клетку."),
            _ => ""
        };

        private RectTransform OpenModal(string title, float height, bool closeButton = true)
        {
            CloseModal();
            pointer = NoPointer;
            modal = RoadTheme.Place(surface, title, 0, 0, Width, Height);
            float opacity = phase == Phase.Memorizing || peeking ? 1 : .86f;
            Image shade = theme.Box(modal, "Shade", -1000, -1000, Width + 2000, Height + 2000,
                new Color(.04f, .06f, .16f, opacity), 0);
            shade.raycastTarget = true;
            Image outer = theme.Box(modal, title, 36, (Height - height) / 2, 468, height, RoadTheme.Rim, 31);
            theme.Box(outer.rectTransform, "İç yüz", 2, 2, 464, height - 4, RoadTheme.Panel, 29);
            if (closeButton)
                theme.Button(outer.rectTransform, "", 388, 25, 51, 49, RoadTheme.Raised, RoadTheme.Cream, CloseModal, "close");
            return outer.rectTransform;
        }

        private void CloseModal()
        {
            if (modal == null)
                return;

            modal.gameObject.SetActive(false);
            Destroy(modal.gameObject);
            modal = null;
        }
    }
}
