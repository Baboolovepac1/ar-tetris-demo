using System;
using System.Collections.Generic;
using UnityEngine;

public enum Language
{
    English,
    Vietnamese,
}

// UI strings in every supported language. The choice is saved and can be changed in Settings.
public static class Localization
{
    private const string PrefKey = "ARTetris.Language";

    // Each entry lists the text per Language, in enum order.
    private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        { "logo.2d",            new[] { "<color=#22D3EE>AR</color> TETRIS", "<color=#22D3EE>AR</color> TETRIS" } },
        { "logo.ar",            new[] { "AR MODE", "CHẾ ĐỘ AR" } },

        { "hud.score",          new[] { "Score", "Điểm" } },
        { "hud.best",           new[] { "Best", "Kỷ lục" } },
        { "hud.next",           new[] { "Next", "Tiếp theo" } },
        { "hud.hold",           new[] { "Hold", "Giữ" } },

        { "stats.title",        new[] { "My Profile", "Hồ sơ" } },
        { "stats.best",         new[] { "High Score:", "Kỷ lục:" } },
        { "stats.time",         new[] { "Time Played:", "Thời gian:" } },
        { "stats.games",        new[] { "Games Played:", "Số ván đã chơi:" } },

        { "settings.title",     new[] { "Settings", "Cài đặt" } },
        { "settings.sound.on",  new[] { "Sound\nOn", "Âm thanh\nBật" } },
        { "settings.sound.off", new[] { "Sound\nOff", "Âm thanh\nTắt" } },
        { "settings.vibration.on",  new[] { "Vibration\nOn", "Rung\nBật" } },
        { "settings.vibration.off", new[] { "Vibration\nOff", "Rung\nTắt" } },
        { "settings.language",  new[] { "Language\nEnglish", "Ngôn ngữ\nTiếng Việt" } },
        { "settings.language.code", new[] { "EN", "VI" } },
        { "settings.blocks.3d", new[] { "Blocks\n3D", "Khối\n3D" } },
        { "settings.blocks.2d", new[] { "Blocks\n2D", "Khối\n2D" } },

        { "menu.play",          new[] { "Play", "Chơi" } },
        { "menu.resume",        new[] { "Resume", "Tiếp tục" } },
        { "menu.restart",       new[] { "Restart", "Chơi lại" } },
        { "menu.home",          new[] { "Main menu", "Về menu" } },
        { "menu.classic",       new[] { "Classic", "Cổ điển" } },
        { "menu.arcade",        new[] { "Arcade", "Arcade" } },
        { "menu.settings",      new[] { "Settings", "Cài đặt" } },
        { "menu.stats",         new[] { "Profile", "Hồ sơ" } },
        { "menu.info",          new[] { "Guide", "Hướng dẫn" } },

        { "fx.multi",           new[] { "{0} in 1!", "{0} in 1!" } },
        { "fx.combo",           new[] { "Combo x{0}", "Combo x{0}" } },
        { "fx.level",           new[] { "Level {0}", "Cấp {0}" } },

        { "gameover.title",     new[] { "Game Over!", "Thua rồi!" } },
        { "gameover.score",     new[] { "Your score", "Điểm của bạn" } },
        { "sprint.done",        new[] { "Finished!", "Hoàn thành!" } },
        { "sprint.best",        new[] { "New record!", "Kỷ lục mới!" } },
        { "sprint.time",        new[] { "Your time", "Thời gian của bạn" } },
        { "hud.lines",          new[] { "Lines", "Hàng" } },
        { "hud.time",           new[] { "Time", "Thời gian" } },
        { "pause.title",        new[] { "Paused", "Tạm dừng" } },

        { "quit.title",         new[] { "Leave this game?", "Rời ván chơi?" } },
        { "quit.message",       new[] { "Your score and progress in this game won't be saved.", "Điểm và tiến trình của ván này sẽ không được lưu." } },
        { "quit.stay",          new[] { "Stay", "Ở lại" } },
        { "quit.leave",         new[] { "Leave", "Rời đi" } },
        { "mode.title",         new[] { "Select Play Mode", "Chọn chế độ chơi" } },
        { "mode.easy",          new[] { "Easy", "Dễ" } },
        { "mode.easy.desc",     new[] { "Relaxed", "Thong thả" } },
        { "mode.normal",        new[] { "Normal", "Thường" } },
        { "mode.normal.desc",   new[] { "x1.5 points", "Điểm x1.5" } },
        { "mode.hard",          new[] { "Hard", "Khó" } },
        { "mode.hard.desc",     new[] { "x2 points", "Điểm x2" } },
        { "mode.classic.title", new[] { "Classic", "Cổ điển" } },
        { "mode.arcade.title",  new[] { "Arcade", "Arcade" } },
        { "mode.sprint",        new[] { "Sprint 40", "Đua 40" } },
        { "mode.sprint.desc",   new[] { "40 lines, timed", "40 hàng, tính giờ" } },
        { "mode.puzzle",        new[] { "Blocks", "Xếp khối" } },
        { "mode.puzzle.desc",   new[] { "Fill rows & columns", "Lấp hàng và cột" } },
        { "mode.ar",            new[] { "AR mode", "Chế độ AR" } },
        { "mode.ar.desc",       new[] { "Play on a real table", "Chơi trên mặt bàn thật" } },

        { "arinfo.title",       new[] { "How to play", "Cách chơi" } },
        { "arinfo.step1",       new[] { "1. Slowly scan the floor or a table", "1. Quét chậm sàn nhà hoặc mặt bàn" } },
        { "arinfo.step2",       new[] { "2. Aim at a spot, tap Play to place the board", "2. Ngắm vị trí, bấm Play để đặt bàn chơi" } },
        { "arinfo.step3",       new[] { "3. Tap Play again to start", "3. Bấm Play lần nữa để bắt đầu" } },
        { "arinfo.step4",       new[] { "Drag to move, tap to rotate, swipe down to drop, swipe up to hold",
                                        "Kéo để di chuyển, chạm để xoay, vuốt xuống để thả, vuốt lên để giữ" } },

        { "ar.scan",            new[] { "Move your device slowly to scan the floor or a table", "Di chuyển máy từ từ để quét sàn hoặc mặt bàn" } },
        { "ar.found",           new[] { "Surface found!", "Đã tìm thấy mặt phẳng!" } },
        { "ar.place",           new[] { "Place board", "Đặt bàn" } },
        { "ar.aim",             new[] { "Aim the middle of the screen at the highlighted surface", "Hướng tâm màn hình vào mặt phẳng được tô sáng" } },
        { "ar.ready",           new[] { "Surface ready. Tap Place board", "Đã ngắm đúng. Bấm Đặt bàn" } },
        { "ar.editor",          new[] { "Press P or tap Place board to preview in Unity", "Nhấn P hoặc Đặt bàn để thử trong Unity" } },
        { "ar.initializing",    new[] { "Starting AR… Allow camera access if asked", "Đang mở AR… Hãy cấp quyền camera nếu được hỏi" } },
        { "ar.unsupported",     new[] { "AR is unavailable. Return Home to play in 2D", "Máy không hỗ trợ AR. Về trang chủ để chơi 2D" } },
        { "ar.install",         new[] { "Install or update the device's AR services", "Hãy cài hoặc cập nhật Google Play Services for AR" } },
        { "ar.installing",      new[] { "Installing AR services…", "Đang cài dịch vụ AR…" } },
        { "ar.light",           new[] { "More light is needed. Move to a brighter surface", "Thiếu sáng. Hãy chọn mặt phẳng sáng hơn" } },
        { "ar.texture",         new[] { "Aim at a surface with visible patterns or edges", "Hướng máy vào bề mặt có họa tiết hoặc đường nét" } },
        { "ar.slow",            new[] { "Move your device more slowly", "Hãy di chuyển điện thoại chậm hơn" } },
        { "ar.camera",          new[] { "Check camera permission and close other camera apps", "Kiểm tra quyền camera và đóng ứng dụng khác đang dùng camera" } },
        { "ar.placed",          new[] { "Board placed!", "Đã đặt bàn chơi!" } },
        { "hud.risk",           new[] { "AI board risk: {0}%", "AI · Rủi ro: {0}%" } },
    };

    public static event Action Changed;

    private static Language? current;

    public static Language Current
    {
        get
        {
            if (current == null)
                current = LoadLanguage();
            return current.Value;
        }
    }

    public static string Get(string key)
    {
        if (Table.TryGetValue(key, out string[] texts))
            return texts[(int)Current];

        Debug.LogWarning("[Localization] Missing key: " + key);
        return key;
    }

    // Every translation, used to pre-render the font's glyphs.
    public static IEnumerable<string> AllTexts()
    {
        foreach (string[] texts in Table.Values)
            foreach (string text in texts)
                yield return text;
    }

    public static void Toggle()
    {
        Set(Current == Language.English ? Language.Vietnamese : Language.English);
    }

    public static void Set(Language language)
    {
        current = language;
        PlayerPrefs.SetInt(PrefKey, (int)language);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    // First launch follows the device language.
    private static Language LoadLanguage()
    {
        Language fallback = Application.systemLanguage == SystemLanguage.Vietnamese
            ? Language.Vietnamese
            : Language.English;

        int saved = PlayerPrefs.GetInt(PrefKey, (int)fallback);
        return Enum.IsDefined(typeof(Language), saved) ? (Language)saved : fallback;
    }
}
