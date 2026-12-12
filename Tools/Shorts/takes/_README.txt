Reusable takes (ShortsScript, see Tools/Shorts/README.md). Each records Claude/Clips/<name>/ at the Game view's
resolution (use 3840x2160). Run one in play mode from MCP execute_code:
    GameViewSize.Set(3840, 2160);  ShortsScript.Run("Tools/Shorts/takes/NAME.take");
Then poll ShortsScript.Status until it starts with "done". library.take records all of them in one go.
