R=/tmp/claude-0/s/374087399219/scratchpad/art_ship
for s in 12 01 09 10 11 15 05 04 07 08 03 06; do
bash $R/f.sh $s rough .5 12
done
echo ALLDONE >> $R/trailer/rough.done
