#!/usr/bin/env python3
"""The table under "The sixty seconds" in docs/story.md is the only place lines are written.
Change it there, run this, and the game's subtitles and the recording script both follow:
    python3 tools/audio/voice_lines.py
"""
import os, re
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..')); VOICE = ROOT + '/Assets/Resources/Audio/Voice'
WHEN = dict(countdown_60='The clock starts. The ship has just been hit.', countdown_30='Half the time is gone.', countdown_10='Ten seconds left, and there is still something tempting to grab.', junk='You have picked up something useless and you know it.', grab_bell='You lift the Bell.',
            mast_warning='The mast is about to come down on the captain.', pip_leap='Pip is hanging in the rigging and has to let go.', pip_catch='The captain has just caught Pip.', oda_found='The captain has come down to you at the pump.', oda_go='You let go of the pump and make for the raft.', doc_found='The captain has found you packing your instruments.', doc_go='A hand on your shoulder: time to leave.', rescued='You have just landed on the raft, safe, and are not making a fuss of it.', full='Both places for the crew are taken. You are staying, and you know it.', throw_good='Something you threw landed on the raft.', throw_miss='It went in the sea.',
            wave='A big wave is about to hit.', stumble='The captain is knocked flat.', aboard='Made it onto the raft.', oda_ashore='The raft lies on the beach and she has just stepped off.', oda_lift='The captain has picked up something too heavy for one, and she takes the other end.', oda_back='The captain wants to push off while she is still ashore. She is already running.', haul_good='Looking at what you saved. There is enough.', haul_poor='Looking at what you saved. There is not enough.', restart='The same night starts again.')
WHO = dict(wren='Starts sure, then talks themselves out of it. Close to the microphone, short of breath, never performing.', pip='Blunt and stubborn. Scared, and would rather drown than say so. Never pleading.', biscuit='A parrot. Repeats what he has heard, without understanding it. Say it in your own voice; the parrot is added afterwards.', oda='Gives instructions.', doc='Polite because he is frightened.')


def read():
    text = open(ROOT + '/docs/story.md', encoding='utf8').read(); part = text[text.index('### The sixty seconds'):]; part = part[:part.index('\n### ', 5)]; trigger = None; out = []
    for row in part.splitlines():
        c = [x.strip() for x in row.strip().strip('|').split('|')]
        if not row.startswith('|') or len(c) < 3 or c[0] in ('Trigger', '---') or set(c[0]) == {'-'}: continue
        trigger = c[0].strip('`') or trigger; who = c[1].lower(); n = 0
        if who == 'nobody': continue
        for piece in re.split(r'\s+/\s+', c[2]):
            words = re.search(r'["“](.*?)["”]', piece); note = re.search(r'\(([^)]*)\)', re.sub(r'["“].*?["”]', '', piece)); n += 1; out.append((who, trigger, n, words[1] if words else '', note[1] if note else ''))
    return out


def main():
    lines = read(); os.makedirs(VOICE, exist_ok=True)
    with open(VOICE + '/lines.txt', 'w', encoding='utf8', newline='\n') as f:
        f.write('# Made by tools/audio/voice_lines.py from the table in docs/story.md. Change the words there, then run it again.\n# file name | words on screen (empty: a sound, no subtitle)\n'); [f.write(f'{w}/{t}_{n} | {s}\n') for w, t, n, s, _ in lines]
    for w in {l[0] for l in lines}: os.makedirs(f'{VOICE}/{w}', exist_ok=True); open(f'{VOICE}/{w}/.gitkeep', 'a').close()
    d = open(ROOT + '/tools/audio/voice_guide.md', encoding='utf8').read(); rows = []; k = 0
    for who in dict.fromkeys(l[0] for l in lines):
        rows += [f'### {who.capitalize()}', '', WHO.get(who, ''), '', '| # | Say | When | File name |', '|---|---|---|---|']
        for w, t, n, s, note in lines:
            if w == who: k += 1; say = f'"{s}"' if s else '(' + note + ')'; say += f' *{note}*' if s and note else ''; rows.append(f'| {k} | {say} | {WHEN.get(t, "")} | `{w}/{t}_{n}.wav` |')
        rows.append('')
    open(ROOT + '/docs/voice-lines.md', 'w', encoding='utf8', newline='\n').write(d.replace('<!-- LINES -->', '\n'.join(rows).rstrip()).replace('<!-- COUNT -->', str(k))); print(k, 'lines')


if __name__ == '__main__': main()
