#!/usr/bin/env python3
"""把 iOS / iPad 触屏适配打到 Open Shapes & Beats 上游工程上。

用法：
    python3 apply_patch.py [工程目录]        # 默认 ./open-shapes-and-beats

做的事：
    1. 目录不存在就 git clone 上游
    2. 用锚点替换改 3 个已有文件（幂等，重复跑不会叠加）
    3. 拷入 2 个新增文件
"""
import pathlib
import shutil
import subprocess
import sys

UPSTREAM = "https://github.com/the-palo/open-shapes-and-beats.git"
HERE = pathlib.Path(__file__).resolve().parent

DEST = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "open-shapes-and-beats")


def patch(rel_path, pairs):
    f = DEST / rel_path
    if not f.exists():
        raise SystemExit(f"找不到 {f}，确认传的是 Open Shapes & Beats 的工程根目录")
    src = f.read_text(encoding="utf-8")
    for old, new in pairs:
        if new in src:
            continue  # 已经打过
        if src.count(old) != 1:
            raise SystemExit(f"{rel_path}: 锚点匹配到 {src.count(old)} 次，上游代码可能变了 ->\n{old[:120]}")
        src = src.replace(old, new, 1)
    f.write_text(src, encoding="utf-8")
    print(f"[ok]  {rel_path}")


def copy_new(rel_path):
    dst = DEST / rel_path
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(HERE / rel_path, dst)
    print(f"[new] {rel_path}")


# ---------------- Assets/Scripts/Level/OSB_Player.cs ----------------
PLAYER_1_OLD = "    public static int numberOfRespawns;\n"
PLAYER_1_NEW = """    public static int numberOfRespawns;

    void OnEnable()
    {
        // 关卡开始：隐藏菜单用的虚拟方向键
        OSB_TouchControls.SetGameplay(true);
    }

    void OnDisable()
    {
        OSB_TouchControls.SetGameplay(false);
    }
"""

PLAYER_2_OLD = "        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))"
PLAYER_2_NEW = """        // ---- iOS / 触屏：摇杆优先，方向换算沿用键盘分支的坐标系（D = +x）----
        if (OSB_TouchControls.Active)
        {
            Vector2 stick = OSB_TouchControls.Move;
            if (stick.sqrMagnitude > 0.0004f)
            {
                movesDuringTheFrame = true;
                p_targetDirection = Mathf.Atan2(-stick.x, stick.y) * Mathf.Rad2Deg;
                return;
            }
        }

""" + PLAYER_2_OLD

PLAYER_3_OLD = "        if (Input.GetKeyDown(KeyCode.Space) && canDash)"
PLAYER_3_NEW = """        bool dashRequested = Input.GetKeyDown(KeyCode.Space) | OSB_TouchControls.ConsumeDash();
        if (dashRequested && canDash)"""

# ---------------- Assets/Scripts/Level/OSB_MainLevelManager.cs ----------------
MAIN_LEVEL_OLD = """        if (Input.GetKeyDown(KeyCode.Escape) && !inPauseMenu && levelActive && !isRewinding)
        {
"""
MAIN_LEVEL_NEW = """        bool escPressed = Input.GetKeyDown(KeyCode.Escape);
        bool backPressed = OSB_TouchControls.ConsumeBack();

        if ((escPressed || backPressed) && !inPauseMenu && levelActive && !isRewinding)
        {
            // 触屏端没有键盘可确认，返回键直接退出关卡
            if (backPressed)
            {
                inPauseMenu = false;
                StopLevel();
                return;
            }

"""

# ---------------- Assets/Scripts/UI/LogicEventToKey.cs ----------------
LOGIC_KEY_OLD = "        if (Input.GetKeyDown(key))"
LOGIC_KEY_NEW = "        if (Input.GetKeyDown(key) || OSB_TouchControls.WasPressed(key))"


def main():
    if not DEST.exists():
        print(f"clone {UPSTREAM} -> {DEST}")
        subprocess.check_call(["git", "clone", "--depth", "1", UPSTREAM, str(DEST)])

    patch("Assets/Scripts/Level/OSB_Player.cs", [
        (PLAYER_1_OLD, PLAYER_1_NEW),
        (PLAYER_2_OLD, PLAYER_2_NEW),
        (PLAYER_3_OLD, PLAYER_3_NEW),
    ])
    patch("Assets/Scripts/Level/OSB_MainLevelManager.cs", [(MAIN_LEVEL_OLD, MAIN_LEVEL_NEW)])
    patch("Assets/Scripts/UI/LogicEventToKey.cs", [(LOGIC_KEY_OLD, LOGIC_KEY_NEW)])

    copy_new("Assets/Scripts/Common/OSB_TouchControls.cs")
    copy_new("Assets/Editor/OSB_iOSBuild.cs")

    print("""
打完了，下一步：
  1. Unity Hub 装 6000.0.41f1，打开上面这个工程目录
  2. Project Settings > Player > Active Input Handling 选 Both（或 Input Manager Old）
  3. 菜单 OSB > iOS > ① 一键配置 + 切换平台，再 ② 构建 Xcode 工程
  4. Xcode 打开 Builds/iOS/Unity-iPhone.xcodeproj，改 Bundle ID、选 Team、连 iPad Run
""")


if __name__ == "__main__":
    main()
