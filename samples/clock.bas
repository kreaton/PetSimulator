; A big digital clock. TI$ is the PET's built-in clock.
10 REM BIG CLOCK
20 INPUT "TIME (HHMMSS)";A$
30 IF LEN(A$)<>6 THEN 20
40 TI$=A$:DIM D$(9,4)
50 FOR D=0 TO 9:FOR R=0 TO 4:READ D$(D,R):NEXT R,D
60 PRINT "{CLR}{DOWN 8}"
70 L$=""
80 T$=TI$:IF T$=L$ THEN 80
90 L$=T$:PRINT "{HOME}{DOWN 9}"
100 FOR R=0 TO 4:PRINT "   ";
110 FOR P=1 TO 6
120 PRINT D$(VAL(MID$(T$,P,1)),R);"  ";
130 IF P=2 OR P=4 THEN PRINT MID$("  ●  ●  ",R*2+1,1);"  ";
140 NEXT P:PRINT:NEXT R
150 GOTO 80
1000 DATA "###","# #","# #","# #","###"
1010 DATA "  #","  #","  #","  #","  #"
1020 DATA "###","  #","###","#  ","###"
1030 DATA "###","  #","###","  #","###"
1040 DATA "# #","# #","###","  #","  #"
1050 DATA "###","#  ","###","  #","###"
1060 DATA "###","#  ","###","# #","###"
1070 DATA "###","  #","  #","  #","  #"
1080 DATA "###","# #","###","# #","###"
1090 DATA "###","# #","###","  #","###"
