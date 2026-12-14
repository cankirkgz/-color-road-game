using RenkYolu.Campaign;
using UnityEngine;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private string RoundTitle => CurrentRound.Mode switch
        {
            RoadMode.Daily => T("Daily Trail", "Тропа дня", "Tagespfad", "Ruta diaria", "Günlük rota"),
            RoadMode.Practice => T("Practice", "Тренировка", "Üben", "Práctica", "Alıştırma"),
            _ => LevelTitle(Difficulty.Level)
        };

        private void ShowDaily()
        {
            RefreshDay();
            RoadJournal today = progress.journal;
            RoadRound challenge = RoadRound.Daily(today.day);
            string title = T("Daily Trail", "Тропа дня", "Tagespfad", "Ruta diaria", "Günlük rota");
            RectTransform card = OpenModal(title, 655);
            theme.Icon(card, "sun", 199, 35, 70, RoadTheme.Amber);
            Label(card, title, 22, 117, 424, 48, 40, RoadTheme.Cream, theme.Display, TextAnchor.MiddleCenter);
            string goal = T("Collect every gold sun. Finish on your starting color with at least 1 point.",
                    "Собери все солнца. Финишируй на цвете старта хотя бы с 1 очком.",
                    "Sammle alle Sonnen. Ende mit mindestens 1 Punkt auf der Startfarbe.",
                    "Recoge todos los soles. Termina en el color de salida con al menos 1 punto.", "Tüm altın güneşlerden geç. Başlangıç renginde en az 1 puanla bitir.");
            Label(card, goal, 32, 181, 404, 83, 21, RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter);
            RectTransform stats = theme.Box(card, "Trail records", 26, 282, 416, 111, RoadTheme.Background, 20).rectTransform;
            ResultStat(stats, T("STREAK", "СЕРИЯ", "SERIE", "RACHA", "SERİ"), Format(progress.trailStreak), 2, 132, RoadTheme.Amber);
            ResultStat(stats, T("LONGEST", "РЕКОРД", "REKORD", "RÉCORD", "EN UZUN"), Format(progress.longestStreak), 140, 136, RoadTheme.Pink);
            ResultStat(stats, T("CLEARS", "ПОБЕДЫ", "SIEGE", "VICTORIAS", "ZAFER"), Format(progress.trailsCleared), 282, 128, RoadTheme.Mint);
            if (today.stars > 0)
            {
                DrawStars(card, 172, 412, 38, today.stars);
                Label(card, T("Best  ", "Лучший счёт  ", "Rekord  ", "Récord  ", "Rekor  ") + Format(today.best), 20, 458, 428, 31,
                    22, RoadTheme.Cream, theme.Bold, TextAnchor.MiddleCenter);
            }
            else
            {
                theme.Icon(card, "gem", 220, 409, 28, RoadTheme.Mint);
                Label(card, T("2 crystals for the first win, plus 1 for each star.",
                    "2 кристалла за первую победу и ещё 1 за каждую звезду.",
                    "2 Kristalle für den ersten Sieg und 1 für jeden Stern.",
                    "2 cristales por la primera victoria y 1 más por cada estrella.", "İlk zafer için 2, her yıldız için 1 kristal kazan."),
                    34, 437, 400, 58, 19, RoadTheme.Mint, theme.Bold, TextAnchor.MiddleCenter);
            }
            theme.Primary(card, today.stars > 0 ? T("Replay", "Переиграть", "Nochmal", "Repetir", "Tekrar oyna") : T("Start Trail", "Начать маршрут", "Pfad starten", "Empezar ruta", "Rotaya başla"),
                28, 513, 412, 64, () =>
                {
                    if (RoadJournal.Today > challenge.Day)
                        ShowDaily();
                    else
                        StartRound(challenge);
                }, "play");
            ResetTimeLabel(card, 599);
        }

        private void ShowPractice()
        {
            string title = T("Practice", "Тренировка", "Üben", "Práctica", "Alıştırma");
            RectTransform card = OpenModal(title, 572);
            Label(card, title, 24, 25, 355, 50, 37, RoadTheme.Cream, theme.Display);
            Label(card, T("Take your time. Tiles stay visible and the score updates as you draw.",
                "Играй без спешки. Клетки видны, а счёт меняется по мере рисования.",
                "Lass dir Zeit. Die Felder bleiben sichtbar und du siehst beim Zeichnen deinen Punktestand.",
                "Sin prisas. Las casillas siguen visibles y los puntos se actualizan al trazar la ruta.", "Acelen yok. Kareler görünür kalır, çizdikçe puanın güncellenir."),
                28, 93, 405, 87, 20, RoadTheme.Muted, theme.Body);
            for (int i = 0; i < 4; i++)
            {
                int size = i + 4;
                Color color = i == 0 ? RoadTheme.Mint : i == 1 ? RoadTheme.Sky : i == 2 ? RoadTheme.Lilac : RoadTheme.Pink;
                Button picker = theme.Button(card, "", 25 + i % 2 * 215, 195 + i / 2 * 123, 202, 111,
                    RoadTheme.Raised, color, () => StartPractice(size));
                var tile = (RectTransform)picker.transform;
                picker.name = size + " × " + size;
                for (int n = 0; n < 9; n++)
                    theme.Box(tile, "Cell", 22 + n % 3 * 14, 36 + n / 3 * 14, 11, 11,
                        n == 4 ? RoadTheme.Muted : color, 3);
                Label(tile, picker.name, 70, 25, 113, 61, 28, RoadTheme.Cream, theme.Display, TextAnchor.MiddleCenter);
            }
            Label(card, T("Practice boards give no stars or crystals.",
                "В тренировке звёзды и кристаллы не начисляются.",
                "Beim Üben gibt es keine Sterne oder Kristalle.",
                "En la práctica no ganas estrellas ni cristales.", "Alıştırmada yıldız veya kristal kazanılmaz."),
                32, 464, 404, 68, 18, RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter);
        }

        private void ShowQuests()
        {
            RefreshDay();
            RoadJournal journal = progress.journal;
            string title = T("Daily quests", "Задания дня", "Tagesaufgaben", "Misiones diarias", "Günlük görevler");
            RectTransform card = OpenModal(title, 730);
            Label(card, title, 26, 25, 350, 53, 36, RoadTheme.Cream, theme.Display);
            Label(card, T("Win rounds to earn extra crystals.", "Побеждай и получай больше кристаллов.", "Gewinne Runden für zusätzliche Kristalle.", "Gana rondas para conseguir más cristales.", "Turları kazan, ek kristaller topla."),
                28, 88, 410, 49, 19, RoadTheme.Muted, theme.Body);
            for (int i = 0; i < 3; i++)
            {
                RoadQuest quest = journal.Quest(i);
                int goal = RoadJournal.Target(quest);
                int count = Mathf.Min(journal.Value(quest), goal);
                bool done = count == goal;
                RectTransform item = theme.Box(card, "Quest", 24, 154 + 143 * i, 420, 129,
                    RoadTheme.Raised, 20).rectTransform;
                Label(item, QuestName(quest), 18, 12, 304, 57, 20, RoadTheme.Cream, theme.Bold);
                theme.Icon(item, done ? "check" : "gem", 363, 25, 30, RoadTheme.Mint);
                if (!done)
                    Label(item, "+" + RoadJournal.QuestReward, 331, 21, 35, 37, 20, RoadTheme.Mint, theme.Bold);
                Label(item, count + " / " + goal, 18, 75, 77, 33, 19, done ? RoadTheme.Mint : RoadTheme.Muted, theme.Bold);
                theme.Box(item, "Track", 98, 87, 299, 10, RoadTheme.Background, 5);
                if (count > 0)
                    theme.Box(item, "Progress", 98, 87, 299f * count / goal, 10, done ? RoadTheme.Mint : RoadTheme.Amber, 5);
            }
            Label(card, T("Rewards are collected automatically.", "Награды зачисляются автоматически.", "Du bekommst Belohnungen automatisch.", "Los premios se recogen automáticamente.", "Ödüller otomatik olarak alınır."),
                22, 594, 424, 55, 18, RoadTheme.Mint, theme.Bold, TextAnchor.MiddleCenter);
            ResetTimeLabel(card, 662);
        }

        private void ResetTimeLabel(RectTransform card, int y) =>
            Label(card, T("New every day at 00:00 UTC", "Обновление в 00:00 UTC", "Täglich neu um 00:00 Uhr UTC", "Cada día a las 00:00 UTC", "Her gün 00.00 UTC'de yenilenir"), 20, y, 428, 31, 16,
                RoadTheme.Muted, theme.Body, TextAnchor.MiddleCenter);

        private string QuestName(RoadQuest quest) => quest switch
        {
            RoadQuest.Wins => T("Win 3 rounds", "Выиграй 3 раунда", "Gewinne 3 Runden", "Gana 3 rondas", "3 tur kazan"),
            RoadQuest.NoPeek => T("Win twice without a peek", "Выиграй дважды без подсказки", "Gewinne zweimal ohne zu spicken", "Gana 2 veces sin usar el ojo", "İpucu kullanmadan 2 tur kazan"),
            RoadQuest.LongRoute => T("Win with 8 or more tiles", "Пройди 8 клеток за победу", "Gewinne mit mindestens 8 Feldern", "Gana con 8 casillas o más", "En az 8 kareden geçerek kazan"),
            RoadQuest.Combo => T("Chain 4 additions in a win", "Сложи 4 числа подряд и победи", "Gewinne mit 4 Additionen in Folge", "Encadena 4 sumas y gana", "Art arda 4 toplama yap ve kazan"),
            RoadQuest.TwoStars => T("Earn at least 2 stars in a round", "Получи 2 звезды за раунд", "Hol in einer Runde mindestens 2 Sterne", "Gana al menos 2 estrellas en una ronda", "Bir turda en az 2 yıldız kazan"),
            _ => T("Pick up 2 crystals on winning routes", "Подбери 2 кристалла в победных раундах", "Sammle bei Siegen 2 Kristalle", "Recoge 2 cristales en rutas ganadoras", "Kazandığın turlarda 2 kristal topla")
        };
    }
}
