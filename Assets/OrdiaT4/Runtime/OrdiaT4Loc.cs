using System.Collections.Generic;
using UnityEngine;

namespace Ordia.T4
{
    /// <summary>JP / EN の表示文字列。L キー（settings 内）で切り替える。</summary>
    public static class OrdiaT4Loc
    {
        public static bool Japanese = Application.systemLanguage == SystemLanguage.Japanese;

        public static void Toggle() { Japanese = !Japanese; }

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> Ja = new Dictionary<string, string>();

        private static void Add(string key, string en, string ja)
        {
            En[key] = en;
            Ja[key] = ja;
        }

        static OrdiaT4Loc()
        {
            // ---- title ----
            Add("title_sub",
                "OPERATIONAL TEST SECTOR 04  //  ADMINISTRATOR FPS",
                "運用試験区画 04  //  ADMINISTRATOR FPS");
            Add("start",
                "CLICK OR PRESS ENTER TO START",
                "クリック / ENTER で開始");
            Add("title_help",
                "ROOT INCIDENTS (A-D): AGENTS + YOUR [E] SUPPORT\nDISPATCH COSTS COMPUTE (CP) - IT REGENERATES OVER TIME\nWAVE LINES: GREEN / YELLOW / RED = TIME UNTIL CASCADE\nCASCADES: USE [F] WITH THE RIGHT ITEM, OR LET AN AGENT CLEAR IT\nWASD MOVE  MOUSE LOOK  SPACE JUMP  SHIFT SPRINT  R RESTART",
                "起点インシデント (A-D): エージェントと [E] 支援で解決\n出動は演算余力 (CP) を消費 — 時間で回復\n波及ライン: 緑 / 黄 / 赤 = 波及発症までの残り時間\n波及アクシデント: 対応アイテムを [F] で使うか、エージェントに任せる\nWASD 移動  マウス 視点   SPACE ジャンプ   SHIFT ダッシュ   R リトライ");
            Add("title_hint",
                "ENTER / CLICK TO START    TAB SETTINGS / INVENTORY    L LANGUAGE    D DEBUG WALK",
                "ENTER / クリックで開始    TAB 設定・インベントリ    L 言語切替    D デバッグ歩行");

            // ---- HUD ----
            Add("sector", "ORDIA T4 // SECTOR 04", "ORDIA T4 // セクター 04");
            Add("time", "TIME {0}", "残り {0}");
            Add("hp", "HP {0}", "HP {0}");
            Add("cp", "CP {0}/{1}", "CP {0}/{1}");
            Add("summary", "ROOT {0}/{1}   PREVENTED {2}   CLEARED {3}", "起点 {0}/{1}   未然防止 {2}   解決 {3}");
            Add("items", "ITEMS {0}/{1}", "アイテム {0}/{1}");
            Add("hud_help", "[TAB] SETTINGS / ITEMS   [L] LANGUAGE", "[TAB] 設定・アイテム   [L] 言語");

            // ---- incident / cascade titles ----
            Add("inc_A", "COOLANT LEVEL LOW", "冷却材残量低下");
            Add("inc_B", "POWER LOAD RISING", "電力負荷上昇");
            Add("inc_C", "VENTILATION STOPPED", "換気停止");
            Add("inc_D", "CONTROL SYSTEM STOPPED", "制御系停止");
            Add("inc_C1", "FREEZE ZONE", "冷凍域");
            Add("inc_C2", "FIRE", "火災");
            Add("inc_C3", "EMERGENCY SHUTTER", "非常シャッター");
            Add("inc_C4", "NO OXYGEN", "無酸素");
            Add("inc_C5", "SYSTEM LOCK", "システムロック");
            Add("inc_C6", "AGENT DOWN", "エージェント停止");

            // ---- status ----
            Add("st_resolved", "RESOLVED", "解決");
            Add("st_unassigned", "UNASSIGNED", "未割当");
            Add("st_agent_stopped", "AGENT STOPPED", "エージェント停止");
            Add("st_en_route", "EN ROUTE {0}", "{0} 移動中");
            Add("st_working", "WORKING {0}%", "作業中 {0}%");
            Add("st_prevented", "PREVENTED", "未然防止");
            Add("st_cleared", "CLEARED", "解決");
            Add("st_tminus", "T-{0}s", "T-{0}秒");
            Add("st_active", "ACTIVE", "発症中");
            Add("st_agent", "AGENT {0}", "{0} 作業中");

            // ---- items ----
            Add("it_extinguisher", "EXTINGUISHER", "消火器");
            Add("it_coldsuit", "COLD SUIT", "耐寒スーツ");
            Add("it_oxygen", "OXYGEN TANK", "酸素ボンベ");
            Add("it_wrench", "WRENCH", "レンチ");
            Add("it_cardkey", "CARD KEY", "カードキー");
            Add("it_energycan", "ENERGY CAN", "エナジー缶");

            // ---- item effects (inventory) ----
            Add("eff_extinguisher", "Extinguishes the FIRE cascade (C2)", "火災 (C2) を消火する");
            Add("eff_coldsuit", "Neutralises the FREEZE ZONE (C1)", "冷凍域 (C1) を解除する");
            Add("eff_oxygen", "Clears NO OXYGEN (C4) and blocks the oxygen push-back", "無酸素 (C4) を解除し、無酸素域の押し戻しを防ぐ");
            Add("eff_wrench", "Releases the EMERGENCY SHUTTER (C3)", "非常シャッター (C3) を開放する");
            Add("eff_cardkey", "Clears the SYSTEM LOCK (C5)", "システムロック (C5) を解除する");
            Add("eff_energycan", "Restarts the downed agent robot (C6)", "停止したエージェントロボ (C6) を再起動する");

            // ---- banners ----
            Add("b_start", "SECTOR 04 // TRACE THE WAVE LINES", "セクター 04 // 波及ラインを追え");
            Add("b_temp_deployed", "TEMP AGENT SOL DEPLOYED // {0}", "臨時エージェント SOL 出動 // {0}");
            Add("b_sol_hold", "SOL HOLD // INSUFFICIENT COMPUTE", "SOL 待機 // 演算余力不足");
            Add("b_sol_withdrawn", "TEMP AGENT SOL WITHDRAWN", "臨時エージェント SOL 撤収");
            Add("b_prevented", "PREVENTED // {0} {1}", "未然防止 // {0} {1}");
            Add("b_root_resolved", "ROOT RESOLVED // {0}", "起点を解決 // {0}");
            Add("b_item_required", "ITEM REQUIRED // {0}", "必要アイテム // {0}");
            Add("b_picked_up", "PICKED UP // {0} ({1}/{2})", "取得 // {0} ({1}/{2})");
            Add("b_no_oxygen", "NO OXYGEN // BLOCKED", "無酸素 // 進入不可");
            Add("b_cascade", "CASCADE // {0} {1}", "波及発生 // {0} {1}");
            Add("b_agent_stopped", "AGENT STOPPED // {0}", "エージェント停止 // {0}");
            Add("b_item_cleared", "ITEM CLEARED // {0} {1}", "アイテムで解決 // {0} {1}");
            Add("b_agent_cleared", "AGENT CLEARED // {0} {1}", "エージェントが解決 // {0} {1}");

            // ---- prompts ----
            Add("p_support", "[E] HOLD TO SUPPORT ROOT {0}  ({1}%)", "[E] 長押しで起点 {0} を支援  ({1}%)");
            Add("p_use_item", "[F] USE {0}", "[F] {0} を使う");
            Add("p_need_item", "NEED {0} - FIND ITEM PAD", "{0} が必要 — アイテムパッドへ");
            Add("p_pickup", "[E] PICK UP  {0}", "[E] {0} を取得");
            Add("b_inventory_full", "INVENTORY FULL (3/3) - USE OR DROP FIRST", "インベントリ満杯 (3/3) — 先に使う");
            Add("lv_0", "L0", "L0");
            Add("lv_1", "L1", "L1");
            Add("lv_2", "L2", "L2");

            // ---- agent robot panel ----
            Add("agents_title", "AGENT ROBOTS", "エージェントロボ");
            Add("ag_no_target", "NO ASSIGNMENT", "担当なし");
            Add("ag_standby", "STANDBY", "待機");
            Add("ag_enroute", "MOVING TO THE SITE", "現場へ移動中");
            Add("ag_working", "WORKING {0}%", "作業中 {0}%");
            Add("ag_done", "RETURNING TO DOCK", "帰投中");
            Add("ag_stopped", "STOPPED - NEEDS ENERGY CAN", "停止 — 要エナジー缶");

            // ---- debug mode ----
            Add("debug_banner", "DEBUG MODE // FREE WALK   (R: TITLE)", "デバッグモード // 自由歩行   (R: タイトル)");
            Add("debug_hud", "DEBUG FREE WALK   [R] TITLE", "デバッグ自由歩行   [R] タイトル");

            // ---- end ----
            Add("e_cleared", "SECTOR CLEAR", "セクタークリア");
            Add("e_cleared_sum", "TIME {0}s   ROOTS {1}   PREVENTED {2}   CASCADES {3}", "時間 {0}秒   起点 {1}   未然防止 {2}   解決 {3}");
            Add("e_timeup", "TIME UP", "タイムアップ");
            Add("e_timeup_sum", "ROOTS {0}/{1}   PREVENTED {2}   CASCADES {3}", "起点 {0}/{1}   未然防止 {2}   解決 {3}");
            Add("e_admindown", "ADMIN DOWN", "ADMIN DOWN");
            Add("e_admindown_sub", "FIRE DAMAGE - USE EXTINGUISHER OR STAY OUT", "火災ダメージ — 消化器を使うか離脱せよ");
            Add("e_retry", "PRESS R TO RETRY", "R でリトライ");
            Add("e_resume", "CLICK TO RESUME", "クリックで再開");

            // ---- sectors / zones / standby ----
            Add("sec_ingress", "COMMAND ROOM", "司令室");
            Add("treadmill_boost", "ENERGY RUNNER - CP FILL x3", "エネルギールームランナー - 充填 x3");
            Add("treadmill_tag", "ENERGY RUNNER", "エネルギー充填ランナー");
            Add("sec_central", "CENTRAL HALL", "中央区画");
            Add("sec_west", "CONTROL BLOCK", "制御ブロック");
            Add("sec_east", "POWER BAY", "電力区画");
            Add("sol_bay", "SOL STANDBY BAY", "SOL 待機ベイ");
            Add("zone_nooxygen", "NO OXYGEN ZONE - KEEP OUT", "無酸素域 — 立入禁止");
            Add("cascade_alert", "CASCADE ALERT // {0} {1}", "波及警報 // {0} {1}");

            // ---- settings ----
            Add("tab_settings", "[1] SETTINGS", "[1] 設定");
            Add("tab_inventory", "[2] INVENTORY", "[2] インベントリ");
            Add("inv_held", "CARRIED ITEMS  {0}/{1}", "所持アイテム  {0}/{1}");
            Add("inv_empty", "-- EMPTY --", "— 空き —");
            Add("inv_all", "ITEM GUIDE   (\u25CF = carried)", "アイテム一覧   (\u25CF = 所持中)");
            Add("inv_footer", "[TAB] NEXT / CLOSE    [1] SETTINGS    [2] INVENTORY    [L] LANGUAGE",
                "[TAB] 切替 / 閉じる    [1] 設定    [2] インベントリ    [L] 言語");
            Add("set_title", "SETTINGS", "設定");
            Add("set_lang", "LANGUAGE  :  {0}", "言語  :  {0}");
            Add("set_lang_en", "ENGLISH", "ENGLISH");
            Add("set_lang_ja", "日本語", "日本語");
            Add("set_lang_hint", "[L] SWITCH LANGUAGE", "[L] 言語を切り替え");
            Add("set_close", "[TAB] CLOSE SETTINGS", "[TAB] 設定を閉じる");
            Add("set_to_title", "RETURN TO TITLE", "タイトルへ戻る");
            Add("set_to_title_hint", "or press [T]", "または [T] キー");
            Add("set_controls",
                "WASD MOVE   MOUSE LOOK   SPACE JUMP   SHIFT SPRINT\n[E] SUPPORT ROOT   [F] USE ITEM   [R] RESTART   ESC CURSOR",
                "WASD 移動   マウス 視点   SPACE ジャンプ   SHIFT ダッシュ\n[E] 起点を支援   [F] アイテム使用   [R] リトライ   ESC カーソル");
        }

        public static string T(string key)
        {
            Dictionary<string, string> d = Japanese ? Ja : En;
            string s;
            if (d.TryGetValue(key, out s)) return s;
            if (En.TryGetValue(key, out s)) return s;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        /// <summary>インシデントの表示名（ID で訳語を引く。無ければ英語タイトルをそのまま）。</summary>
        public static string Incident(string id, string enTitle)
        {
            string key = "inc_" + id;
            string s;
            if ((Japanese ? Ja : En).TryGetValue(key, out s)) return s;
            return enTitle;
        }
    }
}
