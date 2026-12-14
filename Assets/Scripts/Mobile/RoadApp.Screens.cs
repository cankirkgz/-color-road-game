using System;
using RenkYolu.Campaign;
using RenkYolu.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private string CubeName(int style) => style switch
        {
            1 => T("Mischief", "Проказник", "Frechdachs", "Travieso", "Yaramaz"),
            2 => T("Starlight", "Звёздный", "Sternenlicht", "Luz estelar", "Yıldız Işığı"),
            3 => T("Fluffy", "Пушистик", "Flausch", "Pelusín", "Pofuduk"),
            4 => T("Orbit", "Орбита", "Orbit", "Órbita", "Yörünge"),
            5 => T("Ribbon", "Бантик", "Schleife", "Lacito", "Fiyonk"),
            6 => T("Shades", "Стиляга", "Sonnenbrille", "Gafas de sol", "Gözlüklü"),
            7 => T("Scout", "Следопыт", "Späher", "Explorador", "İzci"),
            8 => T("Panda", "Панда", "Panda", "Panda", "Panda"),
            9 => T("Magician", "Фокусник", "Zauberer", "Mago", "Sihirbaz"),
            10 => T("Nova", "Нова", "Nova", "Nova", "Nova"),
            11 => T("Royal", "Монарх", "König", "Realeza", "Kral"),
            _ => T("Classic", "Классика", "Klassiker", "Clásico", "Klasik")
        };
        private static readonly Color[] CubeColors =
        {
            RoadTheme.Amber, RoadTheme.Mint, RoadTheme.Hex(0xCDB2FD), RoadTheme.Pink,
            RoadTheme.Hex(0x81CAFF), RoadTheme.Hex(0xFFEDBA), RoadTheme.Hex(0xFF9773), RoadTheme.Hex(0xB4DE62),
            RoadTheme.Cream, RoadTheme.Hex(0xD6AAFF), RoadTheme.Hex(0x60DBE6), RoadTheme.Hex(0xFF8BB0)
        };

        private void ShowSettings()
        {
            string title = T("Settings", "Настройки", "Einstellungen", "Ajustes", "Ayarlar");
            RectTransform card = OpenModal(title, privacyRequired ? 742 : 671);
            FitNumber(Label(card, title, 27, 24, 350, 53, 42, RoadTheme.Cream, theme.Display), 25);
            Label(card, T("Interface language", "Язык интерфейса", "Sprache", "Idioma del juego", "Oyun dili"), 28, 99, 411, 35, 22, RoadTheme.Muted, theme.Bold);
            LanguageOption(RoadLanguage.English, "English", 28, 147);
            LanguageOption(RoadLanguage.Russian, "Русский", 240, 147);
            LanguageOption(RoadLanguage.German, "Deutsch", 28, 214);
            LanguageOption(RoadLanguage.Spanish, "Español", 240, 214);
            LanguageOption(RoadLanguage.Turkish, "Türkçe", 28, 281);
            LanguageOption(null, T("Automatic", "Авто", "Automatisch", "Automático", "Otomatik"), 240, 281);
            UpdateSoundButton(card, 28, 370, 412);
            if (AdultPlayer || InDemo)
                theme.Button(card, T("Ad-free pass", "Без рекламы", "Werbefrei-Abo", "Pase sin anuncios", "Reklamsız üyelik"), 28, 441, 412, 56,
                    RoadTheme.Lilac, RoadTheme.Ink, ShowMembership, "crown");
            else
                theme.Button(card, T("Restore purchases", "Восстановить покупки", "Käufe wiederherstellen", "Restaurar compras", "Satın alımları geri yükle"), 28, 441, 412, 56,
                    RoadTheme.Raised, RoadTheme.Cream, () => SendBilling("restore")).interactable =
                    BillingCommand != null && !billingBusy && billingState != "unconfigured";
            theme.Button(card, InDemo ? ExitDemoLabel : T("Premium demo", "Премиум-демо", "Premium-Demo", "Demo prémium", "Premium deneme"), 28, 512, 412, 56,
                RoadTheme.Raised, RoadTheme.Mint, () => { if (InDemo) ExitDemo(); else ShowDemo(); });
            theme.Button(card, T("Privacy policy", "Политика конфиденциальности", "Datenschutz", "Política de privacidad", "Gizlilik politikası"), 28, 583, 412, 56,
                RoadTheme.Raised, RoadTheme.Cream, ShowPrivacy);
            if (privacyRequired)
                theme.Button(card, T("Privacy choices", "Конфиденциальность", "Datenschutzoptionen", "Opciones de privacidad", "Gizlilik tercihleri"), 28, 654, 412, 56,
                    RoadTheme.Raised, RoadTheme.Cream, () => OpenAd("privacy", _ => ShowSettings()));

            void LanguageOption(RoadLanguage? option, string name, float x, float y)
            {
                bool selected = option == (InDemo ? language : RoadLocale.Override);
                Button button = theme.Button(card, name, x, y, 200, 56,
                    selected ? RoadTheme.Mint : RoadTheme.Raised, selected ? RoadTheme.Ink : RoadTheme.Cream, () =>
                    {
                        if (selected)
                            return;

                        if (!InDemo) RoadLocale.Save(option);
                        UseLanguage(option ?? RoadLocale.Detect());
                        ShowHome();
                        ShowSettings();
                    });
                if (selected)
                    theme.Icon((RectTransform)button.transform, "diamond", 167, 18, 20, RoadTheme.Ink);
            }
        }

        private void ShowTutorial()
        {
            string title = T("How to Play", "Как играть", "Spielanleitung", "Cómo jugar", "Nasıl oynanır?");
            RectTransform card = OpenModal(title, 741);
            Label(card, title, 27, 23, 350, 48, 39, RoadTheme.Cream, theme.Display);
            TutorialRow(card, 91, "01", T("Memorize", "Запомни", "Einprägen", "Memoriza", "Ezberle"),
                T("Remember the numbers. Matching shapes mean matching colors.",
                    "Запомни числа. Одинаковые значки означают один цвет.",
                    "Merk dir die Zahlen. Gleiche Formen stehen für die gleiche Farbe.",
                    "Recuerda los números. Las figuras iguales tienen el mismo color.", "Sayıları aklında tut. Aynı şekiller aynı rengi gösterir."), RoadTheme.Amber);
            TutorialRow(card, 204, "02", T("Draw a route", "Нарисуй маршрут", "Weg zeichnen", "Traza una ruta", "Rotanı çiz"),
                T("Start at the bottom left. Drag or tap one tile at a time. No diagonals.",
                    "Начни снизу слева. Веди пальцем или нажимай по клеткам. По диагонали нельзя.",
                    "Starte links unten. Wische oder tippe Feld für Feld. Nicht diagonal!",
                    "Empieza abajo a la izquierda. Desliza o toca cada casilla. No valen diagonales.", "Sol alttan başla. Sürükle veya karelere sırayla dokun. Çapraz gidemezsin."), RoadTheme.Mint);
            TutorialRow(card, 323, "03", T("Match your color", "Совпади по цвету", "Startfarbe treffen", "Busca tu color", "Rengini eşleştir"),
                T("Finish on your starting color with 1 point or more. Each match doubles your score after the tile operation.",
                    "Финишируй на цвете старта хотя бы с 1 очком. Совпадение удваивает счёт после хода.",
                    "Ende mit mindestens 1 Punkt auf der Startfarbe. Jeder Treffer verdoppelt nach der Rechnung die Punkte.",
                    "Acaba en el color de salida con al menos 1 punto. Cada coincidencia duplica el resultado de la casilla.", "Başlangıç renginde en az 1 puanla bitir. Her eşleşme işlemden sonra puanı ikiye katlar."), RoadTheme.Pink);
            Tip("eye", 456, RoadTheme.Sky, T("Tap the eye for one quick peek per round.",
                "Нажми на глаз, чтобы подсмотреть один раз за раунд.",
                "Tippe einmal pro Runde aufs Auge, um zu spicken.",
                "Toca el ojo para echar un vistazo una vez por ronda.", "Her turda bir kez göze dokunup tahtaya kısaca bakabilirsin."));
            Tip("sun", 516, RoadTheme.Amber, T("Suns give bonus crystals. On the Daily Trail you need them all to win.",
                "Солнца дают бонус. На тропе дня для победы нужны все солнца.",
                "Sonnen geben Kristalle. Auf dem Tagespfad brauchst du alle.",
                "Los soles dan cristales. En la ruta diaria necesitas todos.", "Güneşler ek kristal verir. Günlük rotada kazanmak için hepsini yakmalısın."));
            Tip("gem", 577, RoadTheme.Mint, T("Collect crystals on winning routes to unlock new cubes.",
                "Собирай кристаллы за победы, чтобы открыть новые кубы.",
                "Sammle bei Siegen Kristalle für neue Würfel.",
                "Gana y recoge cristales para desbloquear cubos.", "Kazandığın turlarda kristal toplayarak yeni küpler aç."));
            theme.Primary(card, phase == Phase.Memorizing ? T("Ready", "Начать", "Bereit", "¡Listo!", "Hazırım") : T("Got It", "Понятно", "Verstanden", "Entendido", "Anladım"),
                27, 647, 414, 60, CloseModal, "check");

            void Tip(string icon, float y, Color accent, string note)
            {
                theme.Icon(card, icon, 33, y + 11, 31, accent);
                Label(card, note, 82, y, 358, 52, 18, RoadTheme.Muted, theme.Body);
            }
        }

        private void TutorialRow(RectTransform parent, float y, string number, string title, string description, Color accent)
        {
            Image badge = theme.Box(parent, title, 27, y + 5, 49, 48, accent, 13);
            Label(badge.rectTransform, number, 0, 0, 49, 48, 19, RoadTheme.Ink, theme.Display, TextAnchor.MiddleCenter);
            Label(parent, title, 89, y, 348, 31, 23, RoadTheme.Cream, theme.Display);
            Label(parent, description, 89, y + 31, 348, 76, 19, RoadTheme.Muted, theme.Body, TextAnchor.UpperLeft);
        }

        private void ShowPause()
        {
            if (phase == Phase.Home || phase == Phase.Result)
                return;

            string title = T("Paused", "Пауза", "Pause", "Pausa", "Duraklatıldı");
            RectTransform card = OpenModal(title, 437);
            Label(card, title, 28, 25, 350, 51, 41, RoadTheme.Cream, theme.Display);
            Label(card, RoundTitle, 30, 79, 410, 32, 20, RoadTheme.Muted, theme.Body);
            theme.Button(card, T("Resume", "Продолжить", "Fortsetzen", "Continuar", "Devam et"), 28, 126, 412, 62, RoadTheme.Mint, RoadTheme.Ink, CloseModal);
            theme.Button(card, T("Restart Level", "Начать заново", "Level neu starten", "Reiniciar nivel", "Bölümü yeniden başlat"), 28, 202, 412, 54, RoadTheme.Raised,
                RoadTheme.Cream, Restart);
            theme.Button(card, T("Main Menu", "Главное меню", "Hauptmenü", "Menú principal", "Ana menü"), 28, 268, 412, 54, RoadTheme.Raised, RoadTheme.Cream, ShowHome);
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

        private string SoundLabel() => progress.muted ? T("Sound Off", "Звук выключен", "Ton aus", "Sonido desactivado", "Ses kapalı") : T("Sound On", "Звук включён", "Ton an", "Sonido activado", "Ses açık");

        private void ShowLevels(int batch)
        {
            RoadStarGoal goal = progress.StarGoal;
            int last = (progress.unlocked - 1) / RoadStarGoal.ChapterSize;
            int visible = Math.Min(last + 1, (int.MaxValue - 1) / RoadStarGoal.ChapterSize);
            batch = batch < 0 ? last : Math.Min(batch, visible);
            bool showGoal = goal.Active && batch == last;
            float offset = showGoal ? 85 : 0;
            string title = T("Levels", "Уровни", "Level", "Niveles", "Bölümler");
            RectTransform card = OpenModal(title, 748 + offset);
            Label(card, title, 26, 22, 349, 52, 39, RoadTheme.Cream, theme.Display);
            Label(card, ChapterTitle(batch), 27, 82, 309, 34, 21, RoadTheme.Sky, theme.Bold);
            long first = (long)batch * RoadStarGoal.ChapterSize + 1;
            long end = Math.Min(first + RoadStarGoal.ChapterSize - 1, int.MaxValue);
            FitNumber(Label(card, Format(first) + "–" + Format(end), 276, 82, 163, 34, 18, RoadTheme.Muted,
                theme.Bold, TextAnchor.MiddleRight), 12);

            // Read the trail across a row, then back along the next.
            Vector2 Point(int index)
            {
                int row = index / 3;
                int col = index % 3;
                return new Vector2(94 + (row % 2 == 0 ? col : 2 - col) * 140, 184 + row * 109);
            }

            for (int i = 1; i <= end - first; i++)
            {
                Color link = first + i <= progress.unlocked ? RoadTheme.Mint : RoadTheme.Rim;
                for (int n = 4; n <= 6; n++)
                {
                    Vector2 pos = Vector2.Lerp(Point(i - 1), Point(i), n / 10f);
                    theme.Box(card, "Trail", pos.x - 4, pos.y - 4, 8, 8, link, 4);
                }
            }

            for (int i = 0; i <= end - first; i++)
            {
                int number = (int)(first + i);
                bool active = number <= progress.unlocked;
                bool current = number == progress.unlocked && !goal.Blocked;
                RoadLevelRecord record = active ? progress.Find(number) : null;
                bool improve = goal.Blocked && goal.Includes(number) && (record?.stars ?? 0) < 3;
                Vector2 pos = Point(i);
                if (current || improve)
                    theme.Box(card, "Halo", pos.x - 56, pos.y - 43, 112, 86, RoadTheme.Amber, 27);
                Button tile = theme.Button(card, "", pos.x - 51, pos.y - 38, 102, 76,
                    current ? RoadTheme.Mint : active ? RoadTheme.Raised : RoadTheme.Rim, RoadTheme.Ink, () => StartLevel(number));
                tile.name = LevelTitle(number);
                tile.interactable = active;
                RectTransform box = (RectTransform)tile.transform;
                FitNumber(Label(box, Format(number), 3, active ? 5 : 17, 96, 41, 28,
                    current ? RoadTheme.Ink : active ? RoadTheme.Cream : RoadTheme.Muted,
                    theme.Display, TextAnchor.MiddleCenter), 12);
                if (record != null)
                    DrawStars(box, 16, 45, 20, record.stars);
                else if (current)
                    theme.Icon(box, "play", 41, 46, 20, RoadTheme.Ink);
                if (number % 5 == 0)
                {
                    RectTransform badge = theme.Box(box, "Sun", 80, -8, 30, 30, RoadTheme.Ink, 15).rectTransform;
                    theme.Icon(badge, "sun", 1, 1, 28, record?.beaconsCleared == true ? RoadTheme.Mint : RoadTheme.Amber);
                }
            }

            if (showGoal)
            {
                DrawStarGoal(card, goal, 25, 563, 418);
                string hint = goal.Blocked
                    ? T("Replay a highlighted level to earn more stars.", "Переиграй выделенный уровень, чтобы получить больше звёзд.",
                        "Hol mehr Sterne in einem markierten Level.", "Repite un nivel marcado para mejorar.", "Daha çok yıldız için sarı çerçeveli bir bölüm seç.")
                    : T("Your best stars count once per level in this region.", "В этой области учитывается лучший результат каждого уровня.",
                        "Pro Level dieser Region zählen deine besten Sterne.", "Cuenta tu mejor resultado de cada nivel de esta zona.",
                        "Bu bölgede her bölümün en iyi yıldız sayısı geçerli.");
                FitNumber(Label(card, hint, 24, 610, 420, 39, 16, RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter), 13);
            }
            theme.Icon(card, "sun", 31, 571 + offset, 28, RoadTheme.Amber);
            FitNumber(Label(card, T("Light every sun for 2 extra crystals.", "Зажги все солнца и получи 2 кристалла.", "Sammle alle Sonnen für 2 Extrakristalle.", "Enciende todos los soles y gana 2 cristales extra.", "2 ek kristal için tüm güneşleri yak."),
                70, 568 + offset, 378, 34, 18, RoadTheme.Amber, theme.Bold), 14);
            Label(card, T("Total score", "Общий счёт", "Gesamtpunkte", "Puntos totales", "Toplam puan"), 30, 610 + offset, 165, 32, 19, RoadTheme.Muted, theme.Body);
            FitNumber(Label(card, Format(progress.TotalScore), 194, 607 + offset, 242, 37, 22,
                RoadTheme.Cream, theme.Bold, TextAnchor.MiddleRight), 13);
            theme.Button(card, T("Previous", "Назад", "Zurück", "Anterior", "Önceki"), 25, 661 + offset, 196, 59, RoadTheme.Raised,
                RoadTheme.Cream, () => ShowLevels(batch - 1), "left").interactable = batch > 0;
            theme.Button(card, T("Next", "Далее", "Weiter", "Siguiente", "Sonraki"), 247, 661 + offset, 196, 59, RoadTheme.Raised,
                RoadTheme.Cream, () => ShowLevels(batch + 1), "right").interactable = batch < visible;
        }

        private void ShowCubes() => ShowCollection(progress.cube / 6);

        private void ShowCollection(int batch)
        {
            string title = T("Cubes", "Кубы", "Würfel", "Cubos", "Küpler");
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
                string note = selected ? T("Selected", "Выбран", "Gewählt", "Elegido", "Seçili") : owned ? T("Select", "Выбрать", "Wählen", "Elegir", "Seç") : Format(RoadProgress.CubeCost(style));
                if (!owned)
                    theme.Icon(box, "diamond", 31, 139, 18, RoadTheme.Mint);
                Label(box, note, owned ? 0 : 12, 134, 136, 26, 17, selected ? RoadTheme.Mint : RoadTheme.Muted,
                    theme.Bold, TextAnchor.MiddleCenter);
            }

            string next = available < RoadProgress.CubeCount
                ? CubeName(available) + "   " + Format(crystals) + " / " + Format(RoadProgress.CubeCost(available))
                : T("Collection complete!", "Коллекция собрана!", "Sammlung komplett!", "¡Colección completa!", "Koleksiyon tamamlandı!");
            Label(card, next, 22, 515, 424, 30, 20, RoadTheme.Cream, theme.Bold, TextAnchor.MiddleCenter);
            theme.Box(card, "Track", 30, 557, 408, 9, RoadTheme.Rim, 5);
            float fill = available == RoadProgress.CubeCount ? 1 : (float)crystals / RoadProgress.CubeCost(available);
            if (fill > 0)
                theme.Box(card, "Unlocked", 30, 557, 408 * fill, 9, RoadTheme.Mint, 5);
            theme.Button(card, T("Previous", "Назад", "Zurück", "Anterior", "Önceki"), 22, 611, 205, 62, RoadTheme.Raised, RoadTheme.Cream,
                () => ShowCollection(batch - 1), "left").interactable = batch > 0;
            theme.Button(card, T("Next", "Далее", "Weiter", "Siguiente", "Sonraki"), 241, 611, 205, 62, RoadTheme.Raised, RoadTheme.Cream,
                () => ShowCollection(batch + 1), "right").interactable = (batch + 1) * 6 < RoadProgress.CubeCount;
        }

        private string StarThresholds(int stars) =>
            (stars < 2 ? T("2 stars at  ", "2 звезды за  ", "2 Sterne ab  ", "2 estrellas con  ", "2 yıldız için  ") + Format(Level.TwoStarScore) + "     " : "") +
            T("3 stars at  ", "3 звезды за  ", "3 Sterne ab  ", "3 estrellas con  ", "3 yıldız için  ") + Format(Level.ThreeStarScore);

        private void ShowResult(RoadRun run)
        {
            phase = Phase.Result;
            pauseButton.gameObject.SetActive(false);
            pointer = NoPointer;
            peekRemaining = 0;
            UpdateButtons();
            boardView.RevealAll();
            boardView.DrawPath(Array.Empty<int>());
            int stars = run.Won ? Level.Stars(run.Score) : 0;
            if (!IsPractice)
                for (int i = 0; i < 3; i++)
                    scoreStars[i].color = stars > i ? RoadTheme.Amber : RoadTheme.Rim;
            int number = Difficulty.Level;
            int frontier = progress.unlocked;
            int before = progress.TotalShards;
            long coinsBefore = progress.Coins;
            int owned = progress.AvailableCubes;
            int quests = progress.journal.Completed;
            bool daily = CurrentRound.Mode == RoadMode.Daily;
            RoadLevelRecord prior = !daily && !IsPractice ? progress.Find(number) : null;
            bool firstClear = run.Won && !IsPractice && (daily
                ? progress.journal.stars == 0 && CurrentRound.Day == progress.journal.day
                : prior == null && number == progress.unlocked);
            bool offer = firstClear && ((AdultPlayer && videoReady) || AdFree) && progress.CanClaimVideo;
            bool best = run.Won && !IsPractice && (daily ? run.Score > progress.journal.best :
                prior == null || run.Score > prior.best);
            if (run.Won && !IsPractice)
            {
                progress.Complete(CurrentRound, run, peeked);
                SaveProgress();
            }

            RoadStarGoal goal = run.Won && CurrentRound.Mode == RoadMode.Campaign ? progress.StarGoalAt(frontier) : default;
            bool showGoal = goal.Includes(number);
            bool choose = showGoal && goal.Blocked;
            bool opened = showGoal && goal.ClearedLast && !choose;
            bool due = firstClear && !choose && AdultPlayer && !daily && !AdFree && Cadence.NewCampaignWin();
            float offset = showGoal ? 55 : 0;
            int earned = progress.TotalShards - before;
            sounds.Result(run.Won);
            RectTransform card = OpenModal("Result", (offer ? 810 : 690) + offset, false);
            if (firstClear && FamilyPlayer && CanReserveBanner)
            {
                reserveBanner = true;
                FitCanvas(false);
            }
            string heading = !run.Won ? T("Try again", "Попробуй снова", "Versuch’s noch mal", "Inténtalo de nuevo", "Tekrar dene") :
                daily ? T("Trail complete!", "Тропа пройдена!", "Pfad geschafft!", "¡Ruta completada!", "Rota tamamlandı!") : IsPractice ? T("Nice route!", "Отличный путь!", "Toller Weg!", "¡Buena ruta!", "Güzel rota!") :
                T("Level complete!", "Уровень пройден!", "Level geschafft!", "¡Nivel superado!", "Bölüm tamamlandı!");
            Label(card, InDemo ? T("DEMO", "ДЕМО", "DEMO", "DEMO", "DEMO") + "  ·  " + RoundTitle : RoundTitle,
                20, 21, 428, 27, 18, RoadTheme.Sky, theme.Bold, TextAnchor.MiddleCenter);
            FitNumber(Label(card, heading, 12, 52, 444, 56, 39, RoadTheme.Cream, theme.Display, TextAnchor.MiddleCenter), 26);
            if (!run.Won)
                Label(card, FailureText(run.Failure), 26, 114, 416, 84, 20, RoadTheme.Pink, theme.Bold, TextAnchor.MiddleCenter);
            else if (IsPractice)
                theme.Icon(card, "infinity", 196, 115, 76, RoadTheme.Sky);
            else
                DrawStars(card, 128, 113, 67, stars, true);

            RectTransform stats = theme.Box(card, "Scores", 26, 208, 416, 111, RoadTheme.Background, 20).rectTransform;
            ResultStat(stats, best ? T("NEW BEST", "РЕКОРД", "REKORD", "RÉCORD", "YENİ REKOR") : T("SCORE", "ОЧКИ", "PUNKTE", "PUNTOS", "PUAN"), Format(run.Score), 4, 200, RoadTheme.Cream);
            theme.Box(stats, "Divider", 207, 19, 2, 73, RoadTheme.Rim, 1);
            ResultStat(stats, T("MAXIMUM", "МАКСИМУМ", "MAXIMUM", "MÁXIMO", "EN YÜKSEK"), Format(Level.Solution.Maximum), 213, 198, RoadTheme.Amber);

            if (IsPractice)
                Label(card, T("Try another route or play a new board.", "Попробуй другой маршрут или новое поле.", "Probiere einen anderen Weg oder ein neues Spielfeld.", "Prueba otra ruta o cambia de tablero.", "Başka bir rota dene veya yeni tahtada oyna."),
                    24, 329, 420, 70, 19, RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter);
            else
            {
                string note = run.Won && stars == 3 ? T("All three stars!", "Все три звезды!", "Alle drei Sterne!", "¡Las tres estrellas!", "Üç yıldız da senin!") :
                    StarThresholds(stars);
                FitNumber(Label(card, note, 18, 330, 432, 37, 18, RoadTheme.Amber, theme.Bold, TextAnchor.MiddleCenter), 13);
                string info = !run.Won ? T("Review the board and try a new route.", "Изучи поле и попробуй другой путь.", "Schau dir das Feld an und probiere einen anderen Weg.", "Revisa el tablero y prueba otra ruta.", "Tahtayı incele ve yeni bir rota dene.") :
                    owned < progress.AvailableCubes ? T("New cube!  ", "Новый куб!  ", "Neuer Würfel!  ", "¡Nuevo cubo!  ", "Yeni küp!  ") + CubeName(progress.AvailableCubes - 1) :
                    quests < progress.journal.Completed ? T("Quest complete!", "Задание выполнено!", "Aufgabe erfüllt!", "¡Misión cumplida!", "Görev tamamlandı!") :
                    earned > 0 ? T("Collected", "Собрано", "Gesammelt", "Has ganado", "Toplandı") : best ? T("Best score saved", "Рекорд сохранён", "Rekord gespeichert", "Récord guardado", "Rekor kaydedildi") : T("Route complete", "Маршрут пройден", "Ziel erreicht", "Ruta completada", "Rota tamamlandı");
                if (earned > 0)
                    info += "   +" + CrystalCount(earned);
                if (progress.Coins > coinsBefore)
                    info += "   +" + Format(progress.Coins - coinsBefore) + T(" coins", " мон.", " Münzen", " monedas", " altın");
                FitNumber(Label(card, info, 18, 374, 432, 34, 19, RoadTheme.Mint, theme.Bold, TextAnchor.MiddleCenter), 13);
            }

            if (showGoal) DrawStarGoal(card, goal, 27, 420, 414);
            bool next = run.Won && !daily && (IsPractice || number < progress.unlocked);
            bool secondaryReplay = choose || next;
            string action = choose ? ChooseLevelLabel : opened ? LevelTitle(progress.unlocked) :
                next ? IsPractice ? T("New board", "Новое поле", "Neues Spielfeld", "Nuevo tablero", "Yeni tahta") : T("Next Level", "Следующий уровень", "Nächstes Level", "Siguiente nivel", "Sonraki bölüm")
                : run.Won ? T("Replay", "Переиграть", "Nochmal", "Repetir", "Tekrar oyna") : T("Try Again", "Попробовать снова", "Erneut versuchen", "Reintentar", "Tekrar dene");
            theme.Primary(card, action, 27, 432 + offset, 414, 66, () =>
            {
                if (choose)
                {
                    ShowHome();
                    ShowLevels(-1);
                }
                else if (!next)
                    Restart();
                else if (IsPractice)
                    StartPractice(Board.Size);
                else
                    NextLevel(opened ? progress.unlocked : number + 1, due);
            }, choose ? "list" : next ? "right" : "undo");
            if (secondaryReplay)
                theme.Button(card, T("Replay", "Переиграть", "Nochmal", "Repetir", "Tekrar oyna"), 27, 526 + offset, 201, 55, RoadTheme.Raised, RoadTheme.Cream, Restart);
            theme.Button(card, T("Main Menu", "Главное меню", "Hauptmenü", "Menú principal", "Ana menü"), secondaryReplay ? 240 : 27, 526 + offset, secondaryReplay ? 201 : 414, 55,
                RoadTheme.Raised, RoadTheme.Cream, ShowHome);
            theme.Button(card, T("Review route", "Разбор пути", "Weg ansehen", "Revisar ruta", "Rotayı incele"), 27, 601 + offset, 414, 57, RoadTheme.Panel, RoadTheme.Sky, () => Review(run));
            if (offer) VideoOffer(card, () => due = false);
        }

        private Button returnToResult;

        private void Review(RoadRun run)
        {
            if (bannerRoom > 0) SendAdCommand("banner", 0, bannerInset);
            modal.gameObject.SetActive(false);
            boardView.DrawPath(route);
            phaseTitle.text = T("Your route", "Твой маршрут", "Dein Weg", "Tu ruta", "Rotan");
            countdown.text = "";
            timerFill.gameObject.SetActive(false);
            drawNote.color = run.Won ? RoadTheme.Mint : RoadTheme.Pink;
            drawNote.text = run.Won
                ? T("Each color match doubles your score.", "Совпадение цвета удваивает счёт.", "Jeder Farbtreffer verdoppelt deine Punkte.", "Cada casilla de tu color duplica tus puntos.", "Her renk eşleşmesi puanını ikiye katlar.")
                : FailureText(run.Failure);

            float y = 819 + extraHeight * .58f;
            bool hasSteps = run.Steps.Count > 1;
            RectTransform controls = RoadTheme.Place(page, "Review", 32, y, 476, 61);
            returnToResult = theme.Button(controls, T("Back to results", "К результатам", "Zum Ergebnis", "Volver al resultado", "Sonuçlara dön"),
                hasSteps ? 79 : 0, 0, hasSteps ? 318 : 476, 61, RoadTheme.Mint, RoadTheme.Ink, null);
            returnToResult.onClick.AddListener(() =>
            {
                modal.gameObject.SetActive(true);
                controls.gameObject.SetActive(false);
                Destroy(controls.gameObject);
                returnToResult = null;
                if (VisibleBannerRoom > 0) SendAdCommand("banner", VisibleBannerRoom, bannerInset);
            });
            if (!hasSteps)
            {
                phaseNote.text = T("Start in the bottom left corner.", "Начни в левом нижнем углу.", "Starte in der Ecke links unten.", "Empieza en la esquina inferior izquierda.", "Sol alt köşeden başla.");
                return;
            }

            int position = run.Steps.Count - 1;
            Button previous = theme.Button(controls, "", 0, 0, 66, 61, RoadTheme.Raised, RoadTheme.Cream, null, "left");
            Button next = theme.Button(controls, "", 410, 0, 66, 61, RoadTheme.Raised, RoadTheme.Cream, null, "right");
            previous.name = T("Previous step", "Шаг назад", "Voriger Schritt", "Paso anterior", "Önceki adım");
            next.name = T("Next step", "Шаг вперёд", "Nächster Schritt", "Paso siguiente", "Sonraki adım");
            previous.onClick.AddListener(() => DisplayStep(position - 1));
            next.onClick.AddListener(() => DisplayStep(position + 1));
            DisplayStep(position);

            void DisplayStep(int index)
            {
                position = Mathf.Clamp(index, 0, run.Steps.Count - 1);
                previous.interactable = position > 0;
                next.interactable = position < run.Steps.Count - 1;
                RoadStep step = run.Steps[position];
                int cell = step.Kind == RoadStepKind.Fall ? run.Steps[position - 1].Cell : step.Cell;
                RoadTile tile = Board[cell];
                string operation = position == 0 ? T("Start", "Старт", "Start", "Salida", "Başlangıç") :
                    step.Kind == RoadStepKind.Fall ? T("Missed landing", "Срыв прыжка", "Landung verfehlt", "Salto fallido", "İniş başarısız") :
                    step.Kind == RoadStepKind.ShortcutBonus ? T("Shortcut +50", "Прыжок +50", "Abkürzung +50", "Atajo +50", "Kısayol +50") :
                    tile.Kind == TileSpecialType.Launcher ? T("Launch", "Прыжок", "Sprung", "Salto", "Fırlatma") :
                    tile.IsRegular ? RoadBoardView.OperationText(tile.Operation) : "−50";
                if (step.ColorBonus)
                    operation += T("   Color ×2", "   Цвет ×2", "   Farbe ×2", "   Color ×2", "   Renk ×2");
                phaseNote.text = T("Step ", "Шаг ", "Schritt ", "Paso ", "Adım ") + (position + 1) + " / " + run.Steps.Count + "     " + operation;
                scoreValue.text = Format(step.Score);
                if (!IsPractice)
                {
                    int shards = 0;
                    for (int i = 0; i <= position; i++)
                        if (run.Steps[i].PickedShard)
                            shards++;
                    shardValue.text = Format(shards);
                }

                Color color = tile.IsRegular ? RoadTheme.ColorOf(tile.Color) : RoadTheme.Lilac;
                boardView.ShowCube(boardView.Center(cell), 0, 0, 0, color, step.Kind == RoadStepKind.Fall);
            }
        }

        private void ResultStat(RectTransform parent, string name, string number, int x, int width, Color accent)
        {
            Label(parent, name, x, 18, width, 24, 15, RoadTheme.Muted, theme.Bold, TextAnchor.MiddleCenter);
            Text text = Label(parent, number, x, 47, width, 49, 32, accent, theme.Display, TextAnchor.MiddleCenter);
            FitNumber(text, 16);
        }

        private void DrawStars(RectTransform parent, float x, float y, float size, int filled, bool animate = false)
        {
            for (int i = 0; i < 3; i++)
            {
                float left = x + i * (size + 5);
                Image star = theme.Icon(parent, "star", left, y, size, i < filled ? RoadTheme.Amber : RoadTheme.Rim);
                if (animate && i < filled)
                {
                    star.rectTransform.pivot = new Vector2(.5f, .5f);
                    star.rectTransform.anchoredPosition = new Vector2(left + size / 2, -y - size / 2);
                    StartCoroutine(PopStar(star.rectTransform, .12f * i));
                }
            }
        }

        private static System.Collections.IEnumerator PopStar(RectTransform star, float delay)
        {
            for (float elapsed = -delay; star != null && elapsed < .32f; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.Clamp01(elapsed / .32f);
                float scale = Mathf.SmoothStep(.08f, 1, t * 1.8f) + .16f * Mathf.Sin(t * Mathf.PI);
                star.localScale = Vector3.one * scale;
                star.localRotation = Quaternion.Euler(0, 0, (1 - t) * -25);
                yield return null;
            }
            if (star != null)
            {
                star.localScale = Vector3.one;
                star.localRotation = Quaternion.identity;
            }
        }

        private string CrystalCount(int count)
        {
            string noun = count == 1 ? T("crystal", "кристалл", "Kristall", "cristal", "kristal")
                : T("crystals", "кристаллов", "Kristalle", "cristales", "kristal");
            if (language == RoadLanguage.Russian)
            {
                int ones = count % 10;
                int lastTwo = count % 100;
                noun = lastTwo is >= 11 and <= 14 ? "кристаллов" :
                    ones == 1 ? "кристалл" : ones is >= 2 and <= 4 ? "кристалла" : "кристаллов";
            }

            return Format(count) + " " + noun;
        }

        private string FailureText(RoadFailure failure) => failure switch
        {
            RoadFailure.NonPositiveScore => T("Finish with at least 1 point to win.", "Для победы набери хотя бы 1 очко.", "Du brauchst am Ziel mindestens 1 Punkt.", "Termina con al menos 1 punto para ganar.", "Kazanmak için en az 1 puanla bitir."),
            RoadFailure.InvalidPath => T("Time's up.", "Время вышло.", "Zeit abgelaufen.", "Se acabó el tiempo.", "Süre doldu."),
            RoadFailure.MissedBeacon => T("Light every gold sun before finishing.", "Зажги все золотые солнца до финиша.", "Sammle vor dem Ziel alle goldenen Sonnen.", "Enciende todos los soles dorados antes de terminar.", "Bitirmeden önce tüm altın güneşleri yak."),
            RoadFailure.WrongColor => T("The cube finished on the wrong color.", "Куб финишировал на клетке другого цвета.", "Der Würfel ist auf der falschen Farbe gelandet.", "El cubo acabó en el color equivocado.", "Küp yanlış renkte durdu."),
            RoadFailure.ObstacleFinish => T("The cube stopped on an obstacle.", "Куб остановился на препятствии.", "Der Würfel ist auf einem Hindernis stehen geblieben.", "El cubo se detuvo en un obstáculo.", "Küp bir engelin üzerinde durdu."),
            RoadFailure.LauncherOffBoard => T("The launcher sent the cube off the board.",
                "Стрелка перебросила куб за пределы поля.",
                "Der Pfeil hat dich aus dem Spielfeld geschleudert.",
                "La flecha lanzó el cubo fuera del tablero.", "Ok küpü tahtanın dışına fırlattı."),
            RoadFailure.LauncherBlocked => T("The launcher's landing tile was blocked.", "Клетка приземления была заблокирована.", "Das Landefeld war blockiert.", "El cubo no pudo aterrizar porque la casilla estaba bloqueada.", "Küpün ineceği kare kapalıydı."),
            RoadFailure.LauncherMissedPath => T("The launcher's landing tile was outside your route.",
                "Клетка приземления не входила в маршрут.",
                "Das Landefeld lag außerhalb deines Weges.",
                "La flecha lanzó el cubo fuera de tu ruta.", "Küpün ineceği kare rotanın dışındaydı."),
            RoadFailure.LauncherRevisit => T("The launcher sent the cube to a tile it had already visited.",
                "Стрелка вернула куб на уже пройденную клетку.",
                "Der Pfeil hat dich auf ein bereits besuchtes Feld geschickt.",
                "La flecha lanzó el cubo a una casilla por la que ya había pasado.", "Ok küpü daha önce geçtiği bir kareye fırlattı."),
            _ => ""
        };

        private RectTransform OpenModal(string title, float height, bool closeButton = true)
        {
            if (modal == null && bannerRoom > 0) SendAdCommand("banner", 0, bannerInset);
            RemoveModal();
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
            RemoveModal();
            if (VisibleBannerRoom > 0) SendAdCommand("banner", VisibleBannerRoom, bannerInset);
        }

        private void RemoveModal()
        {
            refreshShop = null;
            shopDirty = false;
            previewPet = null;
            if (modal == null)
                return;

            modal.gameObject.SetActive(false);
            Destroy(modal.gameObject);
            modal = null;
        }
    }
}
