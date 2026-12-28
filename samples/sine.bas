; Plots a sine curve with DEF FN and TAB. Try other functions in line 20.
10 REM SINE WAVE
20 DEF FNY(X)=18+16*SIN(X)
30 PRINT "{CLR}";
40 FOR X=0 TO 4*π STEP .3
50 PRINT TAB(FNY(X));"●"
60 NEXT X
