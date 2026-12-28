; An endless maze from two graphics characters. Press ESC (STOP) to end it.
10 REM MAZE
20 PRINT "{CLR}";
30 PRINT MID$("╲╱",INT(RND(1)*2)+1,1);
40 GOTO 30
