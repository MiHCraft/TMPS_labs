using System.Numerics;
using Raylib_cs;
using TowerDefense.Enemies;
using TowerDefense.Input;
using TowerDefense.Map;
using TowerDefense.Patterns.Memento;
using TowerDefense.Patterns.Observer;
using TowerDefense.Patterns.Strategy;
using TowerDefense.Towers;

namespace TowerDefense;

internal static class Game
{
    public static void Run(IGameInput input, IReadOnlyList<ITargetingStrategy> strategies)
    {
        const int screenWidth = 1000;
        const int screenHeight = 760;
        const int cellSize = GameWorld.CellSize;
        const int gridX = GameWorld.GridX;
        const int gridY = GameWorld.GridY;

        IEnemyEvents events = new EnemyEvents();
        var world = new GameWorld(events);
        var notifications = new RewardNotifications();
        events.Subscribe(new GoldRewardObserver(world.Session));
        events.Subscribe(notifications);
        bool notificationsEnabled = true;
        var saveSlot = new SaveSlot();
        IGameOriginator originator = world;
        GameSession session = world.Session;
        GameMap map = world.Map;
        List<IEnemy> enemies = world.Enemies;
        List<ITower> towers = world.Towers;
        string status = "F5 saves between waves. F9 restores the save.";

        bool paused = false;

        Raylib.InitWindow(screenWidth, screenHeight, "Tower Defense - Lab 3");
        Raylib.SetTargetFPS(60);

        while (!input.ShouldQuit())
        {
            // 1. Input: restart, pause, start a wave, and build or upgrade towers.
            if (input.IsPressed(GameAction.Restart))
            {
                world.Reset();
                saveSlot.Clear();
                notifications.Clear();
                status = "New game. Save slot cleared.";
                paused = false;
            }

            if (input.IsPressed(GameAction.TogglePause) && !session.IsFinished)
                paused = !paused;

            if (input.IsPressed(GameAction.Save))
            {
                if (world.CanSave)
                {
                    saveSlot.Save(originator);
                    status = "Saved before the next wave.";
                }
                else
                    status = "Save between waves.";
                Console.WriteLine($"Memento: {status}");
            }

            if (input.IsPressed(GameAction.Load))
            {
                bool loaded = saveSlot.Load(originator);
                if (loaded)
                {
                    paused = false;
                    notifications.Clear();
                }
                status = loaded ? "Saved planning state restored." : "Save slot is empty.";
                Console.WriteLine($"Memento: {status}");
            }

            if (input.IsPressed(GameAction.ToggleNotifications))
            {
                notificationsEnabled = !notificationsEnabled;
                if (notificationsEnabled)
                    events.Subscribe(notifications);
                else
                {
                    events.Unsubscribe(notifications);
                    notifications.Clear();
                }
                status = $"Reward notifications {(notificationsEnabled ? "on" : "off")}.";
                Console.WriteLine($"Observer: {status}");
            }

            if (input.IsPressed(GameAction.StartWave) && !paused)
                world.StartWave();

            Vector2 mouse = input.PointerPosition;
            int col = (int)MathF.Floor((mouse.X - gridX) / cellSize);
            int row = (int)MathF.Floor((mouse.Y - gridY) / cellSize);
            bool insideGrid = row >= 0 && row < map.Rows && col >= 0 && col < map.Columns;

            if (
                !paused
                && !session.IsFinished
                && insideGrid
                && input.IsPressed(GameAction.BuildTower)
                && map.CanBuild(row, col)
                && session.TrySpendGold(TowerShop.BuildCost)
            )
            {
                map.BuildTower(row, col);
                towers.Add(TowerShop.Build(CellCenter(row, col)));
            }

            int hoveredTowerIndex = -1;
            if (insideGrid && map.Occupied[row, col])
            {
                Vector2 hoveredCell = CellCenter(row, col);
                hoveredTowerIndex = towers.FindIndex(tower => tower.Position == hoveredCell);
            }

            ITower? hoveredTower = hoveredTowerIndex >= 0 ? towers[hoveredTowerIndex] : null;
            if (hoveredTower != null && !paused && !session.IsFinished)
            {
                foreach (TowerUpgradeOffer offer in TowerShop.UpgradeOffers)
                {
                    if (input.IsPressed(offer.Action))
                        hoveredTower = offer.Buy(hoveredTower, session);
                }

                if (input.IsPressed(GameAction.CycleStrategy))
                {
                    int current = strategies.ToList().FindIndex(
                        strategy => strategy.GetType() == hoveredTower.TargetingStrategy.GetType());
                    hoveredTower.TargetingStrategy = strategies[(current + 1) % strategies.Count];
                    status = $"Strategy: {hoveredTower.TargetingStrategy.Name}.";
                    Console.WriteLine(status);
                }

                towers[hoveredTowerIndex] = hoveredTower;
            }

            // 2. Update: move enemies, fire towers, and process the results.
            if (!paused && !session.IsFinished)
            {
                // Limit the frame time to prevent a large jump after moving the window.
                float deltaTime = MathF.Min(Raylib.GetFrameTime(), 0.1f);
                world.Update(deltaTime);
                notifications.Update(deltaTime);
            }

            // 3. Drawing: display the current data without changing the game logic.
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.DarkGray);
            Raylib.DrawText("TOWER DEFENSE", gridX, 20, 28, Color.White);
            Raylib.DrawText(
                $"Gold: {session.Gold}    Lives: {session.Lives}    "
                    + $"Wave: {session.WaveNumber}/{GameSession.TotalWaves}    Kills: {session.DefeatedEnemies}",
                gridX,
                62,
                20,
                Color.White
            );

            for (int y = 0; y < map.Rows; y++)
            {
                for (int x = 0; x < map.Columns; x++)
                {
                    int px = gridX + x * cellSize;
                    int py = gridY + y * cellSize;
                    Color color = Color.DarkGreen;

                    if (map.Road[y, x])
                        color = Color.Brown;
                    if (map.Occupied[y, x])
                        color = Color.Blue;

                    if (insideGrid && x == col && y == row && !map.Occupied[y, x] && !paused && !session.IsFinished)
                    {
                        bool canBuild = map.CanBuild(y, x) && session.Gold >= TowerShop.BuildCost;
                        color = canBuild ? Color.LightGray : Color.Red;
                    }

                    Raylib.DrawRectangle(px + 1, py + 1, cellSize - 2, cellSize - 2, color);
                }
            }

            foreach (ITower tower in towers)
            {
                Raylib.DrawCircleV(tower.Position, 19, tower.BodyColor);
                Raylib.DrawCircleV(tower.Position, 11, tower.CoreColor);
                if (tower.IsShooting)
                    Raylib.DrawLineEx(tower.Position, tower.LastTargetPosition, 3, Color.SkyBlue);

                if (tower == hoveredTower)
                    Raylib.DrawCircleLines(
                        (int)tower.Position.X,
                        (int)tower.Position.Y,
                        tower.Range,
                        Color.SkyBlue
                    );
            }

            foreach (IEnemy enemy in enemies)
            {
                Raylib.DrawCircleV(enemy.Position, enemy.Radius, enemy.Color);
                if (enemy.HasActiveShield)
                {
                    Raylib.DrawCircleLines(
                        (int)enemy.Position.X,
                        (int)enemy.Position.Y,
                        enemy.Radius + 4,
                        Color.SkyBlue
                    );
                }

                int barX = (int)enemy.Position.X - 20;
                int barY = (int)(enemy.Position.Y - enemy.Radius) - 9;
                Raylib.DrawRectangle(barX, barY, 40, 5, Color.Black);
                Raylib.DrawRectangle(
                    barX,
                    barY,
                    40 * enemy.Health / enemy.MaxHealth,
                    5,
                    Color.Lime
                );
            }

            foreach (RewardMessage message in notifications.Messages)
                Raylib.DrawText(message.Text, (int)message.Position.X - 25,
                    (int)message.Position.Y - 35, 16, Color.Gold);

            Raylib.DrawText("START", gridX - 65, gridY + 2 * cellSize + 22, 16, Color.White);
            Raylib.DrawText(
                "BASE",
                gridX + map.Columns * cellSize + 10,
                gridY + 5 * cellSize + 22,
                16,
                Color.White
            );
            Raylib.DrawText(
                $"Click: build ({TowerShop.BuildCost})  |  SPACE: next wave  |  P: pause  |  R: restart",
                gridX,
                610,
                17,
                Color.White
            );

            string hint = "Defend the base! Hover over a tower to buy upgrades.";
            if (!session.WaveInProgress && !session.IsFinished)
                hint = "Build towers near the road. Hover to upgrade them.";
            if (insideGrid && !paused && !session.IsFinished)
            {
                if (hoveredTower != null)
                {
                    hint = string.Join(
                        "  |  ",
                        TowerShop.UpgradeOffers.Select(offer => offer.GetHint(hoveredTower))
                    );
                }
                else if (map.Road[row, col])
                    hint = "You cannot build on the road.";
                else if (session.Gold < TowerShop.BuildCost)
                    hint = "Not enough gold. Defeat enemies to earn more.";
            }
            Raylib.DrawText(hint, gridX, 640, 18, Color.White);
            string strategyHint = hoveredTower == null
                ? "Hover a tower and press T to change targeting."
                : $"T: targeting = {hoveredTower.TargetingStrategy.Name}";
            Raylib.DrawText(strategyHint, gridX, 665, 18, Color.SkyBlue);
            Raylib.DrawText(
                $"F5: save  |  F9: load  |  O: notifications {(notificationsEnabled ? "on" : "off")}",
                gridX, 690, 18, Color.White);
            Raylib.DrawText(status, gridX, 715, 18, Color.Gold);

            if (paused || session.IsFinished)
            {
                Raylib.DrawRectangle(240, 240, 520, 190, new Color(20, 25, 35, 245));
                string title = paused ? "PAUSED" : "GAME OVER";
                if (session.HasWon)
                    title = "VICTORY!";
                int textWidth = Raylib.MeasureText(title, 40);
                Raylib.DrawText(title, (screenWidth - textWidth) / 2, 275, 40, Color.White);
                string action = paused ? "Press P to continue" : "R: restart  |  F9: load save";
                textWidth = Raylib.MeasureText(action, 22);
                Raylib.DrawText(action, (screenWidth - textWidth) / 2, 350, 22, Color.White);
            }

            Raylib.EndDrawing();
        }

        Raylib.CloseWindow();

        Vector2 CellCenter(int row, int col) => GameWorld.CellCenter(row, col);
    }
}
