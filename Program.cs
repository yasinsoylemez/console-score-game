using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;

class Player
{
    public int X;
    public int Y;
    public string Symbol = "===="; // geniş ve ince
}

class Item
{
    public int X;
    public int Y;
    public char Symbol;
    public int Value;
    public ConsoleColor Color;
}

class Logger
{
    public void Log(string msg)
    {
        File.AppendAllText("log.txt", msg + Environment.NewLine);
    }
}

class Game
{
    int width = 80;
    int height = 25;

    Player player = new Player();
    List<Item> items = new List<Item>();
    Random rand = new Random();
    Logger logger = new Logger();

    int score = 0;
    int speed = 80;
    bool isRunning = true;
    bool isPaused = false;

    int gameMode = 1;
    DateTime startTime;
    DateTime lastChallengeCheck;
    int scoreAtLastCheck = 0;

    string highScoreFile = "";
    int highScore = 0;

    public void Start()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            try
            {
                Console.SetWindowSize(width, height + 5);
                Console.SetBufferSize(width, height + 5);
            }
            catch { }
        }

        ShowMenu();
        LoadHighScore();
        ResetGame();
        GameLoop();
    }

    void ShowMenu()
    {
        Console.Clear();
        Console.WriteLine("=== GELİŞMİŞ OYUN FINAL (macOS Uyumlu) ===\n");

        Console.WriteLine("MOD SEÇ:");
        Console.WriteLine("1 - 30 saniye");
        Console.WriteLine("2 - 60 saniye");
        Console.WriteLine("3 - Challenge (süresiz)");

        var key = Console.ReadKey(true).Key;
        gameMode = key == ConsoleKey.D2 ? 2 : key == ConsoleKey.D3 ? 3 : 1;

        highScoreFile = gameMode == 1 ? "highscore_30.txt" :
                        gameMode == 2 ? "highscore_60.txt" : "highscore_challenge.txt";

        Console.Clear();
        Console.WriteLine("=== KURALLAR ===");
        Console.WriteLine("- Ok tuşları ile hareket et");
        Console.WriteLine("- YEŞİL = +1 puan");
        Console.WriteLine("- SARI = +2 puan");
        Console.WriteLine("- KIRMIZI = -1 puan (kaçın!)");
        Console.WriteLine("- P tuşu ile pause aç/kapa, pause menüsünde devam veya bitir seç");
        Console.WriteLine("- Challenge modu: süresiz, skor sıfırlanmaz, objeler hızlı");
        Console.WriteLine("- Challenge modunda her 15 sn'de 5 skor alamazsan oyun biter");
        Console.WriteLine("- Objeler animasyonlu kayarak düşer");
        Console.WriteLine("- Basılı tutma ile akıcı hareket");
        Console.WriteLine("- Her oyun modu için ayrı High Score\n");

        Console.WriteLine("Başlamak için tuşa bas...");
        Console.ReadKey();
    }

    void LoadHighScore()
    {
        if (File.Exists(highScoreFile))
        {
            int.TryParse(File.ReadAllText(highScoreFile), out highScore);
        }
    }

    void SaveHighScore()
    {
        if (score > highScore)
        {
            highScore = score;
            File.WriteAllText(highScoreFile, highScore.ToString());
        }
    }

    void ResetGame()
    {
        player.X = width / 2;
        player.Y = height - 2;
        score = 0;
        items.Clear();
        isRunning = true;
        isPaused = false;
        startTime = DateTime.Now;
        lastChallengeCheck = DateTime.Now;
        scoreAtLastCheck = 0;

        speed = gameMode == 3 ? 60 : 80; // Challenge modu hızlı
    }

    void GameLoop()
    {
        Console.CursorVisible = false;

        while (isRunning)
        {
            HandleInput();

            if (!isPaused)
            {
                Update();
                Draw();
                CheckGameMode();
            }
            else
            {
                PauseMenu();
            }

            Thread.Sleep(speed);
        }

        SaveHighScore();
        GameOver();
    }

    void HandleInput()
    {
        while (Console.KeyAvailable)
        {
            var key = Console.ReadKey(true).Key;
            logger.Log($"INPUT → {key}");

            if (!isPaused && key == ConsoleKey.P)
            {
                isPaused = true; // pause aç
                return;
            }

            if (!isPaused)
            {
                if (key == ConsoleKey.LeftArrow && player.X > 0) player.X -= 2;
                if (key == ConsoleKey.RightArrow && player.X < width - 5) player.X += 2;
            }
        }
    }

    void PauseMenu()
    {
        Console.SetCursorPosition(0, height + 1);
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("PAUSED - C: devam et | Q: oyunu bitir");

        while (isPaused)
        {
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true).Key;
                if (key == ConsoleKey.C) isPaused = false;
                if (key == ConsoleKey.Q) { isRunning = false; isPaused = false; }
            }
            Thread.Sleep(50);
        }
    }

    void Update()
    {
        if (rand.Next(0, 10) < 5)
        {
            Item item = new Item();
            item.X = rand.Next(0, width - 1);
            item.Y = 0;

            int type = rand.Next(0, 3);
            if (type == 0) { item.Symbol = '■'; item.Value = 1; item.Color = ConsoleColor.Green; }
            else if (type == 1) { item.Symbol = '◆'; item.Value = 2; item.Color = ConsoleColor.Yellow; }
            else { item.Symbol = 'X'; item.Value = -1; item.Color = ConsoleColor.Red; }

            items.Add(item);
        }

        for (int i = 0; i < items.Count; i++)
        {
            items[i].Y++;
            if (rand.Next(0, 3) == 0) items[i].X += rand.Next(-1, 2);
            if (items[i].X < 0) items[i].X = 0;
            if (items[i].X > width - 1) items[i].X = width - 1;

            if (items[i].Y == player.Y && items[i].X >= player.X && items[i].X <= player.X + 3)
            {
                score += items[i].Value;
                if (items[i].Value > 0) GoodBeep();
                else BadBeep();
                logger.Log($"COLLISION → score={score}");

                items.RemoveAt(i);
                i--;
            }
        }

        items.RemoveAll(i => i.Y >= height);

        // Challenge modu kontrolü: her 15 saniyede 5 skor almazsa bitir
        if (gameMode == 3 && (DateTime.Now - lastChallengeCheck).TotalSeconds >= 15)
        {
            if ((score - scoreAtLastCheck) < 5) isRunning = false;
            scoreAtLastCheck = score;
            lastChallengeCheck = DateTime.Now;
        }
    }

    void CheckGameMode()
    {
        if (gameMode == 1 && (DateTime.Now - startTime).TotalSeconds > 30) isRunning = false;
        if (gameMode == 2 && (DateTime.Now - startTime).TotalSeconds > 60) isRunning = false;
    }

    void Draw()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.SetCursorPosition(player.X, player.Y);
        Console.Write(player.Symbol);

        foreach (var item in items)
        {
            Console.ForegroundColor = item.Color;
            Console.SetCursorPosition(item.X, item.Y);
            Console.Write(item.Symbol);
        }

        Console.ForegroundColor = ConsoleColor.White;
        Console.SetCursorPosition(0, height);
        Console.Write($"Score: {score}  High Score: {highScore}");
    }

    void GameOver()
    {
        Console.Clear();
        Console.WriteLine("Oyun Bitti!");
        Console.WriteLine("Skor: " + score);
        Console.WriteLine("High Score: " + highScore);
        Console.WriteLine("R: tekrar | Q: çık");

        while (true)
        {
            var key = Console.ReadKey(true).Key;
            if (key == ConsoleKey.R) { Start(); break; }
            if (key == ConsoleKey.Q) break;
        }
    }

    void GoodBeep()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) Console.Beep(800, 100);
            else Console.Write("\a");
        }
        catch { Console.Write("\a"); }
    }

    void BadBeep()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) Console.Beep(200, 200);
            else Console.Write("\a\a");
        }
        catch { Console.Write("\a\a"); }
    }
}

class Program
{
    static void Main()
    {
        new Game().Start();
    }
}