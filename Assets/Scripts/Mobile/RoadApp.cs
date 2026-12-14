using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using RenkYolu.Campaign;
using RenkYolu.Grid;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    [DisallowMultipleComponent]
    public sealed partial class RoadApp : MonoBehaviour
    {
        private enum Phase { Home, Memorizing, Drawing, Walking, Result }

        private const string SaveKey = "RenkYolu.Campaign.1";
        private const int StarRulesVersion = 1;
        private const float Width = 540;
        private const float Height = 900;
        private const float BoardExtent = 476;
        private const int NoPointer = int.MinValue;

        private readonly List<int> route = new List<int>();
        private RoadTheme theme;
        private RoadLanguage language;
        private CultureInfo numberCulture;
        private RoadAudio sounds;
        private RoadProgress progress;
        private RectTransform safeRoot;
        private Canvas canvas;
        private RectTransform surface;
        private RectTransform page;
        private RectTransform modal;
        private Rect lastSafeArea;
        private Vector2Int lastResolution;
        internal RoadRound CurrentRound { get; private set; }
        private RoadLevel Level => CurrentRound.Level;
        private bool IsPractice => CurrentRound.Mode == RoadMode.Practice;
        private bool tutorialShown;
        private bool peeked;
        private float peekRemaining;
        private bool peeking => peekRemaining > 0;
        private Button pauseButton;
        private Button peekButton;
        private Button skipButton;
        private Image[] scoreStars;
        private RoadBoardView boardView;
        private Phase phase;
        private float clock;
        private int displaySecond = -1;
        private int pointer = NoPointer;
        private bool startedOnEnd;
        private bool arrivalChangedRoute;
        private Vector2 lastPointer;
        private int currentCell;
        private Color cubePaint;
        private Text phaseTitle;
        private Text phaseNote;
        private Text countdown;
        private Text drawNote;
        private Text scoreValue;
        private Text shardValue;
        private Image timerFill;
        private Button confirmButton;
        private Button undoButton;
        private Coroutine walking;
        private RoadCube menuCube;
        private bool suspended;
        private int holdThroughFrame = -1;

        // Android can put the full time spent in another Activity into the resume frame.
        // Ignore that frame and the first redraw, then only charge time the player could see.
        internal float PlaySeconds(float delta) =>
            suspended || activeAd != null || Time.frameCount <= holdThroughFrame ? 0 : Mathf.Clamp(delta, 0, .25f);

        private float PlayDelta => PlaySeconds(Time.unscaledDeltaTime);

        private RoadBoard Board => Level.Board;
        private RoadDifficulty Difficulty => Level.Difficulty;
        private int ContinueAt => progress.unlocked;

        private void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            double start = Time.realtimeSinceStartupAsDouble;
#endif
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.runInBackground = false;
            UseLanguage(RoadLocale.Load());
            theme = new RoadTheme();
            progress = LoadProgress();
            sounds = new RoadAudio(gameObject) { Muted = progress.muted };
            var input = new GameObject("Giriş", typeof(EventSystem), typeof(InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
            BuildCanvas();
            audience = LocalAudience();
            ShowHome();
            if (audience == Audience.Unset) ShowAgePrompt();
#if UNITY_ANDROID && !UNITY_EDITOR
            Debug.Log($"Huehop home built in {(Time.realtimeSinceStartupAsDouble - start) * 1000:F0} ms from Awake");
#endif
        }

        private void Update()
        {
            if (UpdateAds()) return;
            FitCanvas();
            UpdateShop();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (agePrompt)
                    SelectAudience(Audience.Skipped);
                else if (returnToResult != null)
                    returnToResult.onClick.Invoke();
                else if (phase == Phase.Result)
                    ShowHome();
                else if (modal != null)
                    CloseModal();
                else if (phase != Phase.Home)
                    ShowPause();
            }

            if (suspended || modal != null)
                return;
            if (phase != Phase.Home) companion?.Show(petSeat, Time.unscaledTime);

            if (phase == Phase.Home && menuCube != null)
            {
                AnimateHome();
                if (Time.unscaledTime >= nextDayCheck)
                {
                    nextDayCheck = Time.unscaledTime + 2;
                    if (RoadJournal.Today > progress.journal.day)
                        ShowHome();
                }
                return;
            }

            if (phase != Phase.Memorizing && phase != Phase.Drawing)
                return;

            if (IsPractice)
                return;
            if (peeking)
            {
                peekRemaining -= PlayDelta;
                if (!peeking)
                    EndPeek();
            }
            clock = Mathf.Max(0, clock - PlayDelta);
            UpdateTimer();
            if (clock > 0)
                return;

            if (phase == Phase.Memorizing)
                StartDrawing();
            else if (route.Count >= 2)
                ConfirmRoute();
            else
                ShowResult(CurrentRound.Play(Array.Empty<int>()));
        }

        private void OnApplicationPause(bool isPaused)
        {
            suspended = isPaused;
            if (!isPaused) holdThroughFrame = Time.frameCount + 1;
            pointer = NoPointer;
            SendAdCommand("pause", isPaused ? 1 : 0);
            if (!isPaused) SendBilling("resume");
        }

        private void BuildCanvas()
        {
            var obj = new GameObject("Renk Yolu Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            obj.transform.SetParent(transform, false);
            canvas = obj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RectTransform canvasRect = (RectTransform)obj.transform;
            Image fullBleed = theme.Box(canvasRect, "Arka plan", 0, 0, 0, 0, RoadTheme.Background, 0);
            Stretch(fullBleed.rectTransform);
            safeRoot = RoadTheme.Place(canvasRect, "Güvenli alan", 0, 0, 0, 0);
            surface = RoadTheme.Place(safeRoot, "Oyun ekranı", 0, 0, Width, Height);
            surface.anchorMin = surface.anchorMax = surface.pivot = new Vector2(.5f, .5f);
            surface.anchoredPosition = Vector2.zero;
            FitCanvas();
        }

        private void FitCanvas(bool redraw = true)
        {
            var resolution = new Vector2Int(Screen.width, Screen.height);
            Rect area = Screen.safeArea;
            if (area.width <= 1 || area.height <= 1)
                area = new Rect(0, 0, resolution.x, resolution.y);
            if ((redraw && area == lastSafeArea && resolution == lastResolution) || resolution.x < 2 || resolution.y < 2)
                return;

            lastSafeArea = area;
            lastResolution = resolution;
            UpdateBanner(ref area);
            safeRoot.anchorMin = new Vector2(area.xMin / resolution.x, area.yMin / resolution.y);
            safeRoot.anchorMax = new Vector2(area.xMax / resolution.x, area.yMax / resolution.y);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
            float scale = Mathf.Min(area.width / Width, area.height / Height);
            canvas.scaleFactor = scale;
            float padding = Mathf.Clamp((area.height / scale - Height) / 2, 0, 148);
            if (Mathf.Abs(padding - extraHeight) > .5f)
            {
                extraHeight = padding;
                if (redraw && phase == Phase.Home && page != null && modal == null)
                    ShowHome();
            }
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void NewPage(string name)
        {
            CloseModal();
            if (walking != null)
            {
                StopCoroutine(walking);
                walking = null;
            }

            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }

            pointer = NoPointer;
            menuCube = null;
            page = RoadTheme.Place(surface, name, 0, 0, Width, Height);
        }

        private void StartLevel(int number)
        {
            if (number < 1 || number > progress.unlocked)
                return;

            RefreshDay();
            StartRound(RoadRound.Campaign(progress.seed, number));
        }

        private void StartPractice(int size) => StartRound(RoadRound.Practice(Guid.NewGuid().GetHashCode(), size));

        private void Restart()
        {
            if (CurrentRound.Mode == RoadMode.Daily && RoadJournal.Today > CurrentRound.Day)
            {
                ShowHome();
                ShowDaily();
                return;
            }

            RefreshDay();
            StartRound(CurrentRound);
        }

        private void StartRound(RoadRound next)
        {
            holdThroughFrame = Time.frameCount + 1;
            Application.targetFrameRate = 60;
            reserveBanner = false;
            FitCanvas(false);
            CurrentRound = next;
            int bonus = progress.TakeMemoryBonus(next.Mode);
            memorySeconds = Difficulty.MemorySeconds + bonus;
            if (bonus > 0) SaveProgress();
            NewPage(RoundTitle);
            route.Clear();
            peeked = false;
            peekRemaining = 0;
            currentCell = RoadBoard.Start;
            cubePaint = RoadTheme.ColorOf(Board.StartColor);
            phase = Phase.Memorizing;
            CreateStage();
            if (IsPractice)
                StartDrawing();
            else if (CurrentRound.Mode == RoadMode.Campaign && Difficulty.Level == 1 && progress.Find(1) == null && !tutorialShown)
            {
                tutorialShown = true;
                ShowTutorial();
            }
        }

        private void CreateStage()
        {
            float shift = extraHeight * .58f;
            theme.Scenery(page, -extraHeight - 40, 620 + 2 * extraHeight, true);
            float top = 18 - shift;
            string header = CurrentRound.Mode == RoadMode.Campaign ? ChapterTitle((Difficulty.Level - 1) / RoadStarGoal.ChapterSize) : Application.productName;
            if (InDemo) header = T("Demo  ·  Progress not saved", "Демо  ·  Игра не сохраняется", "Demo  ·  Ohne Speichern", "Demo  ·  No se guarda el progreso", "Demo  ·  İlerleme kaydedilmez");
            Label(page, header.ToUpper(numberCulture), 30, top, 354, 23, 16, RoadTheme.Sky, theme.Bold);
            FitNumber(Label(page, RoundTitle, 29, top + 22, 304, 52, 37, RoadTheme.Cream, theme.Display), 20);
            companion = Companion(page, 44);
            petSeat = new Vector2(405, top + 46);
            companion?.Show(petSeat, 0);
            Label(page, Board.Size + " × " + Board.Size, companion == null ? 335 : 281, top + 23, 100, 48, 22, RoadTheme.Muted,
                theme.Bold, TextAnchor.MiddleCenter);
            pauseButton = theme.Button(page, "", 449, top + 18, 60, 54, RoadTheme.Raised, RoadTheme.Cream, ShowPause, "pause");

            float statsY = 104 - shift * .72f;
            RectTransform stats = theme.Box(page, "Score", 28, statsY, 484, 79, RoadTheme.Panel, 21).rectTransform;
            Label(stats, T("SCORE", "ОЧКИ", "PUNKTE", "PUNTOS", "PUAN"), 17, 9, 140, 20, 14, RoadTheme.Muted, theme.Bold);
            scoreValue = Label(stats, "0", 17, 28, 152, 40, 29, RoadTheme.Cream, theme.Display);
            FitNumber(scoreValue, 14);
            Label(stats, T("MAXIMUM", "МАКСИМУМ", "MAXIMUM", "MÁXIMO", "EN YÜKSEK"), 182, 9, 169, 20, 14, RoadTheme.Muted, theme.Bold);
            FitNumber(Label(stats, Format(Level.Solution.Maximum), 182, 28, 174, 40, 29,
                RoadTheme.Cream, theme.Display), 14);
            scoreStars = new Image[3];
            if (!IsPractice)
            {
                for (int i = 0; i < 3; i++)
                    scoreStars[i] = theme.Icon(stats, "star", 367 + 31 * i, 8, 28, RoadTheme.Rim);
                theme.Icon(stats, "gem", 381, 44, 21, RoadTheme.Mint);
                shardValue = Label(stats, "0", 411, 35, 63, 37, 21, RoadTheme.Mint, theme.Display);
            }
            else
                theme.Icon(stats, "infinity", 395, 14, 48, RoadTheme.Sky);

            float statusY = 194 - shift * .34f;
            phaseTitle = Label(page, "", 31, statusY, 390, 36, 27, RoadTheme.Cream, theme.Display);
            phaseNote = Label(page, "", 32, statusY + 37, 407, 28, 17, RoadTheme.Muted, theme.Body);
            countdown = Label(page, "", 442, statusY + 6, 64, 48, 32, RoadTheme.Amber, theme.Display, TextAnchor.MiddleCenter);
            theme.Box(page, "Time", 32, statusY + 76, 476, 6, RoadTheme.Rim, 3);
            timerFill = theme.Box(page, "Time remaining", 32, statusY + 76, 476, 6, RoadTheme.Amber, 3);
            timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Horizontal;
            boardView = new RoadBoardView(theme, Board, page, 32, 294, BoardExtent, progress.cube, T("START", "СТАРТ", "START", "SALIDA", "BAŞLA"), HandleGesture, CurrentRound.Beacons, IsPractice,
                Wearing(WearSlot.Outfit), Wearing(WearSlot.Accessory));
            float actions = 819 + shift;
            drawNote = Label(page, "", 24, 772 + shift * .26f, 492, 40, 17, RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter);
            FitNumber(drawNote, 13);
            undoButton = theme.Button(page, "", 32, actions, 66, 61, RoadTheme.Raised, RoadTheme.Cream, Undo, "undo");
            peekButton = theme.Button(page, "", 108, actions, 66, 61, RoadTheme.Raised, RoadTheme.Sky, Peek, "eye");
            peekButton.name = T("Peek", "Подсказка", "Spicken", "Vistazo", "İpucu");
            float confirmX = IsPractice ? 108 : 184;
            confirmButton = theme.Button(page, T("Confirm Route", "Подтвердить маршрут", "Weg bestätigen", "Confirmar ruta", "Rotayı onayla"), confirmX, actions, 508 - confirmX, 61,
                RoadTheme.Mint, RoadTheme.Ink, ConfirmRoute);
            skipButton = theme.Button(page, T("Draw now", "Рисовать", "Jetzt zeichnen", "Trazar ahora", "Çizime başla"), 32, actions, 476, 61, RoadTheme.Mint, RoadTheme.Ink, StartDrawing, "right");
            int savedStars = CurrentRound.Mode == RoadMode.Campaign ? progress.Find(Difficulty.Level)?.stars ?? 0 : 0;
            SetPhase(Phase.Memorizing, memorySeconds, T("Memorize the board", "Запомни поле", "Präge dir das Feld ein", "Memoriza el tablero", "Tahtayı ezberle"),
                memorySeconds > Difficulty.MemorySeconds ? T("Memory bonus   +5s", "Бонус памяти   +5 с", "Mehr Zeit zum Merken   +5s", "Tiempo extra   +5 s", "Ezber bonusu   +5 sn") :
                    T("Remember the starting color and values.", "Запомни цвет старта и числа.", "Merk dir die Startfarbe und die Zahlen.", "Recuerda el color de salida y los números.", "Başlangıç rengini ve sayıları aklında tut."),
                savedStars is 1 or 2 ? StarThresholds(savedStars) :
                T("Aim for 3 stars", "Цель на 3 звезды", "Ziel für 3 Sterne", "Objetivo de 3 estrellas", "3 yıldız hedefi") + "   " + Format(Level.ThreeStarScore), RoadTheme.Amber);
            UpdateGoal();
        }

        private void StartDrawing()
        {
            if (phase != Phase.Memorizing || modal != null)
                return;
            if (!IsPractice)
                boardView.Hide();
            string note = Difficulty.Level switch
            {
                1 => T("Drag from Start to a tile of the same color.",
                    "Веди от старта до такого же цвета.",
                    "Ziehe vom Start zu einem gleichfarbigen Feld.",
                    "Desliza desde la salida hasta el mismo color.", "Başlangıçtan aynı renkteki bir kareye sürükle."),
                6 => T("Striped walls block your route.", "Полосатые стены перекрывают путь.", "Gestreifte Mauern versperren den Weg.", "Los muros de rayas te cortan el paso.", "Çizgili duvarlardan geçemezsin."),
                8 => T("Arrows launch the cube one tile ahead.", "Стрелка сдвигает куб на одну клетку.", "Pfeile katapultieren dich ein Feld weiter.", "Las flechas te lanzan una casilla más allá.", "Oklar küpü bir kare ileri fırlatır."),
                12 => T("Spikes cost 50 points and break your combo.",
                    "Шипы отнимают 50 очков и сбрасывают комбо.",
                    "Stacheln kosten 50 Punkte und beenden deine Kombo.",
                    "Las púas restan 50 puntos y rompen el combo.", "Dikenler 50 puan götürür ve serini bozar."),
                _ => T("Tap the eye for one quick peek.", "Нажми на глаз, чтобы подсмотреть.", "Tippe aufs Auge, um kurz zu spicken.", "Toca el ojo para echar un vistazo.", "Kısaca bakmak için göze dokun.")
            };
            SetPhase(Phase.Drawing, Difficulty.DrawingSeconds, T("Draw your route", "Нарисуй маршрут", "Zeichne deinen Weg", "Traza tu ruta", "Rotanı çiz"),
                T("Move up, down, left or right.", "Ходи вверх, вниз, влево или вправо.", "Nach oben, unten, links oder rechts.", "Avanza en horizontal o en vertical.", "Yukarı, aşağı, sağa veya sola ilerle."),
                IsPractice ? T("Finish on your starting color with at least 1 point.",
                    "Финишируй на цвете старта хотя бы с 1 очком.",
                    "Lande mit mindestens 1 Punkt auf der Startfarbe.",
                    "Acaba en el color de salida con al menos 1 punto.", "Başlangıç renginde en az 1 puanla bitir.") : note, RoadTheme.Mint);
            UpdateGoal();
        }

        private void Peek()
        {
            if (phase != Phase.Drawing || peeked || IsPractice || modal != null)
                return;
            pointer = NoPointer;
            peeked = true;
            peekRemaining = 1.8f;
            boardView.RevealAll();
            boardView.DrawPath(route);
            sounds.Shard();
            UpdateButtons();
        }

        private void EndPeek()
        {
            peekRemaining = 0;
            boardView.Hide();
            boardView.DrawPath(route);
        }

        private void UpdateGoal()
        {
            if (CurrentRound.Beacons == 0)
                return;
            int count = 0;
            foreach (int cell in route)
                if ((CurrentRound.Beacons & (1UL << cell)) != 0)
                    count++;
            string message = CurrentRound.Mode == RoadMode.Daily ? T("Light every sun", "Зажги все солнца", "Sammle alle Sonnen", "Enciende todos los soles", "Tüm güneşleri yak") :
                progress.Find(Difficulty.Level)?.beaconsCleared == true ? T("Bonus collected", "Бонус получен", "Bonus geholt", "Premio recogido", "Bonus alındı") :
                T("Bonus suns (+2 crystals)", "Солнца (+2 кристалла)", "Bonussonnen (+2 Kristalle)", "Soles extra (+2 cristales)", "Bonus güneşler (+2 kristal)");
            drawNote.text = message + "   " + count + " / " + CurrentRound.BeaconCount;
            drawNote.color = count == CurrentRound.BeaconCount ? RoadTheme.Mint : RoadTheme.Amber;
        }

        private void SetPhase(Phase next, float time, string title, string note, string tip, Color accent)
        {
            phase = next;
            clock = time;
            displaySecond = -1;
            pointer = NoPointer;
            phaseTitle.text = title;
            phaseNote.text = note;
            drawNote.text = tip;
            drawNote.color = RoadTheme.Muted;
            countdown.color = accent;
            timerFill.color = accent;
            UpdateTimer();
            UpdateButtons();
        }

        private void UpdateTimer()
        {
            bool timed = !IsPractice && (phase == Phase.Memorizing || phase == Phase.Drawing);
            timerFill.gameObject.SetActive(timed);
            if (!timed)
            {
                countdown.text = "";
                return;
            }

            int seconds = Mathf.CeilToInt(clock);
            if (seconds != displaySecond)
            {
                displaySecond = seconds;
                countdown.text = Format(seconds);
                if (phase == Phase.Drawing)
                    countdown.color = seconds <= 5 ? (Color)RoadTheme.Pink : RoadTheme.Mint;
            }

            int duration = phase == Phase.Memorizing ? memorySeconds : Difficulty.DrawingSeconds;
            timerFill.fillAmount = clock / duration;
        }

        private void UpdateButtons()
        {
            bool drawing = phase == Phase.Drawing;
            skipButton.gameObject.SetActive(phase == Phase.Memorizing);
            peekButton.gameObject.SetActive(drawing && !IsPractice);
            undoButton.gameObject.SetActive(drawing);
            confirmButton.gameObject.SetActive(drawing);
            peekButton.interactable = drawing && !peeked;
            confirmButton.interactable = phase == Phase.Drawing && route.Count >= 2;
            undoButton.interactable = phase == Phase.Drawing && route.Count > 0;
        }

        private void HandleGesture(int id, Vector2 screen, GesturePhase gesture)
        {
            if (phase != Phase.Drawing || modal != null || peeking)
                return;

            Vector2 point = boardView.LocalPoint(screen);
            if (gesture == GesturePhase.Start)
            {
                if (pointer != NoPointer)
                    return;

                int cell = boardView.CellAt(point);
                if (cell < 0)
                    return;
                if (!Board[cell].Walkable)
                {
                    SpawnFeedback(cell, T("WALL", "СТЕНА", "MAUER", "MURO", "DUVAR"), RoadTheme.Pink, false);
                    return;
                }
                if (route.Count == 0 && cell != RoadBoard.Start)
                {
                    if (!Board.Adjacent(RoadBoard.Start, cell))
                    {
                        SpawnFeedback(RoadBoard.Start, T("START HERE", "НАЧНИ ЗДЕСЬ", "HIER STARTEN", "EMPIEZA AQUÍ", "BURADAN BAŞLA"), RoadTheme.Amber, false);
                        return;
                    }
                    route.Add(RoadBoard.Start);
                }

                pointer = id;
                lastPointer = point;
                arrivalChangedRoute = false;
                startedOnEnd = route.Count > 0 && route[route.Count - 1] == cell;
                VisitCell(cell);
                return;
            }

            if (pointer != id)
                return;

            // Sample the drag segment so a quick swipe still visits the squares it crossed.
            int samples = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(lastPointer, point) / (boardView.TileSize * .32f)), 1, 120);
            for (int i = 1; i <= samples; i++)
                VisitCell(boardView.CellAt(Vector2.Lerp(lastPointer, point, i / (float)samples)), true);
            lastPointer = point;
            if (gesture == GesturePhase.End)
            {
                if (startedOnEnd && !arrivalChangedRoute && route.Count > 0 &&
                    boardView.CellAt(point) == route[route.Count - 1])
                    Undo();

                pointer = NoPointer;
            }
        }

        private void VisitCell(int cell, bool dragging = false)
        {
            if (cell < 0 || !Board[cell].Walkable)
                return;

            int last = route.Count > 0 ? route[route.Count - 1] : -1;
            if (cell == last)
                return;

            int seen = route.IndexOf(cell);
            if (dragging && last >= 0 && !Board.Adjacent(last, cell))
                return;

            if (seen >= 0)
                route.RemoveRange(seen + 1, route.Count - seen - 1);
            else if (RoadRules.CanExtend(Board, last, cell, 0))
                route.Add(cell);
            else
                return;

            arrivalChangedRoute = true;
            PaintRoute();
            sounds.Select();
        }

        private void Undo()
        {
            if (phase != Phase.Drawing || route.Count == 0)
                return;

            route.RemoveAt(route.Count - 1);
            PaintRoute();
            sounds.Select();
        }

        private void PaintRoute()
        {
            boardView.DrawPath(route);
            UpdateGoal();
            if (IsPractice)
                scoreValue.text = Format(route.Count > 1 ? CurrentRound.Play(route).Score : 0);
            UpdateButtons();
        }

        private void ConfirmRoute()
        {
            if (phase != Phase.Drawing || route.Count < 2 || modal != null)
                return;

            if (peeking)
                EndPeek();
            scoreValue.text = "0";
            RoadRun result = CurrentRound.Play(route);
            SetPhase(Phase.Walking, 0, T("Cube on the move", "Куб в пути", "Würfel unterwegs", "Cubo en marcha", "Küp yola çıktı"),
                T("Your score changes as tiles are revealed.",
                    "Очки меняются по мере открытия клеток.",
                    "Jedes Feld kann deinen Punktestand ändern.",
                    "La puntuación cambia al revelar cada casilla.", "Kareler açıldıkça puanın değişir."),
                T("Tile values apply in route order.", "Значения клеток применяются по порядку.", "Die Felder zählen in der Reihenfolge deines Weges.", "Las casillas se aplican en orden.", "İşlemler rota sırasına göre yapılır."), RoadTheme.Mint);
            walking = StartCoroutine(AnimateWalk(result));
        }

        private IEnumerator AnimateWalk(RoadRun run)
        {
            int walked = 0;
            int shards = 0;
            long lastScore = 0;
            foreach (RoadStep step in run.Steps)
            {
                if (step.Kind == RoadStepKind.Fall)
                {
                    Vector2 from = boardView.Center(currentCell);
                    Vector2 to = step.Cell >= 0 ? boardView.Center(step.Cell) : from + FallDirection();
                    yield return Jump(from, to, cubePaint, RoadTheme.Pink, true, true);
                    break;
                }

                if (step.Kind == RoadStepKind.ShortcutBonus)
                {
                    ShowScore(step.Score);
                    lastScore = step.Score;
                    SpawnFeedback(step.Cell, T("+50 SHORTCUT", "+50 ЗА ПРЫЖОК", "+50 ABKÜRZUNG", "+50 ATAJO", "+50 KISAYOL"), RoadTheme.Mint, true);
                    continue;
                }

                RoadTile tile = Board[step.Cell];
                bool skipped = step.Kind == RoadStepKind.Skipped;
                if (!skipped && (walked > 0 || step.Cell != RoadBoard.Start))
                {
                    Color next = tile.IsRegular ? RoadTheme.ColorOf(tile.Color) : tile.Kind == TileSpecialType.Spike
                        ? RoadTheme.Pink : RoadTheme.Hex(0xDDBAFF);
                    bool launch = step.Kind == RoadStepKind.Launch;
                    sounds.Hop(walked);
                    yield return Jump(boardView.Center(currentCell), boardView.Center(step.Cell), cubePaint,
                        next, launch, false);
                    currentCell = step.Cell;
                    cubePaint = next;
                }

                boardView.Reveal(step.Cell, step.PickedShard);
                bool picked = step.PickedShard && !IsPractice;
                if (picked)
                {
                    shardValue.text = Format(++shards);
                    sounds.Shard();
                }

                string message = step.ColorBonus ? T("COLOR ×2", "ЦВЕТ ×2", "FARBE ×2", "COLOR ×2", "RENK ×2") :
                    tile.Kind == TileSpecialType.Spike ? "−50" :
                    step.Combo >= 3 && !skipped ? T("COMBO ", "КОМБО ", "KOMBO ", "COMBO ", "SERİ ") + Format(step.Combo) :
                    step.Score != lastScore && step.Cell != RoadBoard.Start ? RoadBoardView.OperationText(tile.Operation) : "";
                if (message.Length > 0 || picked)
                {
                    if (picked && message.Length == 0)
                        message = T("+1 CRYSTAL", "+1 КРИСТАЛЛ", "+1 KRISTALL", "+1 CRISTAL", "+1 KRİSTAL");
                    SpawnFeedback(step.Cell, message,
                        tile.Kind == TileSpecialType.Spike ? RoadTheme.Pink : RoadTheme.Mint,
                        picked || step.ColorBonus || tile.Kind == TileSpecialType.Spike);
                }

                ShowScore(step.Score);
                lastScore = step.Score;
                if (walked < route.Count && step.Cell == route[walked])
                    walked++;
                boardView.DrawPath(route, Mathf.Max(0, walked - 1));
            }

            boardView.DrawPath(Array.Empty<int>());
            boardView.RevealAll();
            yield return PauseableDelay(.42f);
            walking = null;
            ShowResult(run);
        }

        private void ShowScore(long score)
        {
            scoreValue.text = Format(score);
            if (!IsPractice)
            {
                int stars = score > 0 ? Level.Stars(score) : 0;
                for (int i = 0; i < 3; i++)
                    scoreStars[i].color = stars > i ? RoadTheme.Amber : RoadTheme.Rim;
            }
        }

        private Vector2 FallDirection()
        {
            Vector2 direction = Board[currentCell].Direction switch
            {
                GridDirection.Up => Vector2.down,
                GridDirection.Down => Vector2.up,
                GridDirection.Left => Vector2.left,
                _ => Vector2.right
            };
            return direction * boardView.TileSize * .7f;
        }

        private IEnumerator Jump(Vector2 from, Vector2 to, Color start, Color end, bool launch, bool fall)
        {
            float duration = launch ? .28f : .185f;
            float time = 0;
            float direction = Mathf.Sign(to.x - from.x);
            while (time < duration)
            {
                if (!suspended && modal == null)
                    time += PlayDelta;
                float t = Mathf.Clamp01(time / duration);
                float arc = Mathf.Sin(t * Mathf.PI);
                float rise = arc * boardView.TileSize * (launch ? .58f : .31f);
                if (fall)
                    rise -= Mathf.Pow(t, 4) * boardView.TileSize * .40f;
                float squash = t > .76f ? Mathf.Sin((t - .76f) / .24f * Mathf.PI) * .18f : -arc * .16f;
                Color color = Color.Lerp(start, end, Mathf.SmoothStep(0, 1, (t - .24f) / .65f));
                boardView.ShowCube(Vector2.Lerp(from, to, t), rise, squash, -direction * arc * (launch ? 28 : 13),
                    color, launch || fall);
                yield return null;
            }

            boardView.ShowCube(to, fall ? -boardView.TileSize * .40f : 0, 0, 0, end, fall);
        }

        private IEnumerator PauseableDelay(float duration)
        {
            while (duration > 0)
            {
                if (!suspended && modal == null)
                    duration -= PlayDelta;
                yield return null;
            }
        }

        private void SpawnFeedback(int cell, string message, Color color, bool showSparks)
        {
            Vector2 center = boardView.Center(cell);
            Text popup = boardView.Floating(center, message, color);
            StartCoroutine(Dissolve(popup, new Vector2(0, 22), .35f));
            if (!showSparks)
                return;

            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90 + 45) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Image spark = boardView.Spark(center + direction * 17, 11 + i * 2, color);
                StartCoroutine(Dissolve(spark, direction * boardView.TileSize * .36f, .38f));
            }
        }

        private IEnumerator Dissolve(Graphic graphic, Vector2 offset, float duration)
        {
            Vector2 origin = graphic.rectTransform.anchoredPosition;
            Color color = graphic.color;
            float timer = 0;
            while (graphic != null && timer < duration)
            {
                if (modal == null && !suspended)
                    timer += PlayDelta;
                float t = Mathf.Clamp01(timer / duration);
                graphic.rectTransform.anchoredPosition = origin + offset * t;
                graphic.color = new Color(color.r, color.g, color.b, 1 - t * t);
                yield return null;
            }

            if (graphic != null)
                Destroy(graphic.gameObject);
        }

        private static RoadProgress LoadProgress()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    RoadProgress save = JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(SaveKey));
                    if (save != null && save.levels != null && save.unlocked > 0 &&
                        save.cube >= 0 && save.cube < save.AvailableCubes)
                    {
                        if (save.starRulesVersion < StarRulesVersion)
                        {
                            save.RefreshEarlyStars();
                            save.starRulesVersion = StarRulesVersion;
                            save.OpenDay(RoadJournal.Today);
                            WriteProgress(save);
                        }
                        return save;
                    }
                }
                catch (ArgumentException)
                {
                    // A damaged save starts a new campaign using the existing install's legacy progress, if any.
                }
            }

            var fresh = new RoadProgress(Guid.NewGuid().GetHashCode()) { starRulesVersion = StarRulesVersion };
            fresh.unlocked = Mathf.Clamp(PlayerPrefs.GetInt("UnlockedLevel", 1), 1, 20);
            fresh.legacyScore = Math.Max(0, PlayerPrefs.GetInt("TotalScore", 0));
            // ShowHome opens today's journal and persists the new save in one write.
            return fresh;
        }

        private void SaveProgress()
        {
            if (!InDemo) WriteProgress(progress);
        }

        private static void WriteProgress(RoadProgress save)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        private Text Label(RectTransform parent, string value, float x, float y, float w, float h,
            int size, Color color, Font font, TextAnchor anchor = TextAnchor.MiddleLeft) =>
            theme.Text(parent, value, x, y, w, h, size, color, font, anchor);

        private void UseLanguage(RoadLanguage selected)
        {
            language = selected;
            numberCulture = CultureInfo.GetCultureInfo(T("en-US", "ru-RU", "de-DE", "es-ES", "tr-TR"));
        }

        private string T(string english, string russian, string german, string spanish, string turkish) => language switch
        {
            RoadLanguage.Russian => russian,
            RoadLanguage.German => german,
            RoadLanguage.Spanish => spanish,
            RoadLanguage.Turkish => turkish,
            _ => english
        };
        private string Format(long number) => number.ToString("#,0", numberCulture);
        private string LevelTitle(int number) => T("Level ", "Уровень ", "Level ", "Nivel ", "Bölüm ") + Format(number);

        private static void FitNumber(Text label, int smallest)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = smallest;
            label.resizeTextMaxSize = label.fontSize;
            // Give Unity both bounds so translated text shrinks before it overlaps nearby controls.
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }
}
