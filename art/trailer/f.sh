cd /home/user/ahoy/tools/art/trailer; export TRAILER_STOCK=/tmp/claude-0/s/374087399219/scratchpad/art_ship/trailer/stock.blend
sh=$1; shift; out=$1; shift
nice -n 4 /tmp/claude-0/s/374087399219/scratchpad/bl/bin/python -B film.py /tmp/claude-0/s/374087399219/scratchpad/art_ship/trailer/$out "$1" "$2" $sh "${@:3}" 2>&1 | grep --line-buffered "FRAME\|SHOT\|EVENTS\|Error\|File\|assert" | grep -v "Fra:" >> /tmp/claude-0/s/374087399219/scratchpad/art_ship/trailer/$out.$sh.log
