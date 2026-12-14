using System.Collections;
using RenkYolu.Grid;
using UnityEngine;
using UnityEngine.UI;
using static RenkYolu.Mobile.RoadTheme;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private string JuniorTitle => T("Junior", "Малышам", "Junior", "Júnior", "Minikler");

        // All state belongs to this modal. No campaign turn, timer, rewards or save.
        private void ShowJunior()
        {
            var card = OpenModal(JuniorTitle, 830);
            Label(card, JuniorTitle, 25, 17, 340, 57, 38, Cream, theme.Display);
            string prompt = T("Find the matching shapes", "Найди такие же фигуры", "Finde die passenden Formen", "Busca las figuras iguales", "Aynı şekilleri bul");
            Text instruction = Label(card, prompt, 20, 74, 428, 38, 24, Cream, theme.Bold, TextAnchor.MiddleCenter);
            FitNumber(instruction, 18);

            theme.Box(card, "Guide", 24, 126, 420, 111, Background, 25);
            var friend = new RoadCube(theme, card, 67);
            theme.Icon(card, "right", 134, 164, 34, Cream);
            Image sample = theme.Box(card, "Match", 187, 137, 89, 89, Mint, 22);
            Image symbol = theme.Icon(sample.rectTransform, "star", 13, 13, 63, Ink);
            var marks = new Image[3];
            for (int i = 0; i < marks.Length; i++)
                marks[i] = theme.Icon(card, "ring", 298 + i * 42, 163, 36, Rim);

            const int pitch = 140;
            Image board = theme.Box(card, "Junior board", 24, 253, 420, 420, Background, 24);
            board.raycastTarget = true;
            var random = new System.Random(System.Guid.NewGuid().GetHashCode());
            // Keep the same shape/color pairings as the campaign, with a fresh trio on replay.
            bool star = random.Next(2) == 0, ring = random.Next(2) == 0, triangle = random.Next(2) == 0;
            string[] shapes = { star ? "star" : "hex", ring ? "ring" : "plus", triangle ? "triangle" : "diamond" };
            Color[] colors = {
                ColorOf(star ? TileColorType.Yellow : TileColorType.Orange),
                ColorOf(ring ? TileColorType.Blue : TileColorType.Green),
                ColorOf(triangle ? TileColorType.Red : TileColorType.Purple)
            };
            int[] order = { 0, 1, 2, 0, 1, 2, 0, 1, 2 };
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            var tiles = new Image[9];
            var symbols = new Image[9];
            var checks = new Image[9];
            int found = 0, target = random.Next(3);
            float jump = 0, hint = 0;
            for (int i = 0; i < order.Length; i++)
            {
                int x = i % 3 * pitch + 7, y = i / 3 * pitch + 5;
                Color color = colors[order[i]];
                theme.Box(board.rectTransform, "Depth", x, y + 5, 126, 125, Color.Lerp(color, Ink, .48f), 25);
                tiles[i] = theme.Box(board.rectTransform, "Tile", x, y, 126, 125, color, 25);
                var tile = tiles[i].rectTransform;
                theme.Box(tile, "Highlight", 23, 5, 80, 3, new Color(1, 1, 1, .45f), 1);
                symbols[i] = theme.Icon(tile, shapes[order[i]], 63, 62, 72, Ink);
                symbols[i].rectTransform.pivot = new Vector2(.5f, .5f);
                checks[i] = theme.Icon(tile, "check", 88, 83, 34, Cream);
                checks[i].enabled = false;
            }

            Text tip = Label(card, T("Tap or slide at your own pace", "Касайся фигур или веди пальцем", "Tippe oder wische in deinem Tempo", "Toca o desliza el dedo a tu ritmo", "Dilediğin hızda dokun veya kaydır"),
                18, 682, 432, 41, 21, Muted, theme.Bold, TextAnchor.MiddleCenter);
            FitNumber(tip, 16);
            theme.Primary(card, T("New shapes", "Ещё раз", "Neue Formen", "Nuevas figuras", "Yeni şekiller"), 24, 738, 420, 62, ShowJunior, "undo");
            int lastCell = -1;
            Vector2 previous = default;
            board.gameObject.AddComponent<RoadGesture>().Callback = Touch;
            Guide();
            StartCoroutine(Animate());

            void Guide()
            {
                sample.color = colors[target];
                symbol.sprite = theme.Symbol(found == 9 ? "check" : shapes[target]);
                for (int i = 0; i < marks.Length; i++)
                {
                    bool filled = found == 9 || i < found % 3;
                    marks[i].sprite = theme.Symbol(filled ? "check" : "ring");
                    marks[i].color = filled ? colors[target] : Rim;
                }
            }

            void Touch(int id, Vector2 screen, GesturePhase gesture)
            {
                if (suspended || found == 9 || !board.gameObject.activeInHierarchy) return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(board.rectTransform, screen, null, out var point);
                point.y = -point.y;
                if (gesture == GesturePhase.Start)
                {
                    if (pointer != NoPointer) return;
                    pointer = id;
                    previous = point;
                    lastCell = -1;
                }
                if (pointer != id) return;
                int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(previous, point) / 40), 1, 36);
                for (int step = 1; step <= steps && found < 9; step++)
                {
                    Vector2 p = Vector2.Lerp(previous, point, (float)step / steps);
                    if (p.x < 0 || p.y < 0 || p.x >= 420 || p.y >= 420) continue;
                    int cell = (int)p.y / pitch * 3 + (int)p.x / pitch;
                    if (cell == lastCell || checks[cell].enabled) continue;
                    lastCell = cell;
                    if (order[cell] != target) { hint = 1; continue; }
                    checks[cell].enabled = true;
                    tiles[cell].color = Raised;
                    symbols[cell].color = colors[target];
                    found++;
                    jump = 1;
                    if (found == 9)
                    {
                        instruction.text = T("You found them all!", "Все фигуры найдены!", "Du hast alle gefunden!", "¡Las has encontrado todas!", "Hepsini buldun!");
                        tip.text = T("Great job!", "Отлично!", "Klasse!", "¡Muy bien!", "Harika!");
                        sounds.Result(true);
                    }
                    else if (found % 3 == 0)
                    {
                        target = (target + 1) % 3;
                        sounds.Shard();
                    }
                    else sounds.Hop(found);
                    Guide();
                }
                previous = point;
                if (gesture == GesturePhase.End || found == 9) pointer = NoPointer;
            }

            IEnumerator Animate()
            {
                while (card != null && card.gameObject.activeInHierarchy)
                {
                    float wave = Mathf.Sin(Time.unscaledTime * 3.5f);
                    float leap = Mathf.Sin(jump * Mathf.PI);
                    friend.Draw(new Vector2(82, 194), 3 + wave * 3 + leap * 18, -.09f * leap,
                        wave * 4 + leap * 10, colors[target], leap > .55f);
                    for (int i = 0; i < order.Length; i++)
                    {
                        bool match = !checks[i].enabled && order[i] == target;
                        float scale = match ? 1.06f + .08f * wave + .17f * hint : 1;
                        symbols[i].rectTransform.localScale = Vector3.one * scale;
                    }
                    jump = Mathf.Max(0, jump - PlayDelta * 2.8f);
                    hint = Mathf.Max(0, hint - PlayDelta * 1.5f);
                    yield return null;
                }
            }
        }
    }
}
