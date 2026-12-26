"""Writes mod/Data/Reclaimer.xml. The layer positions and the motion are the ones in the approved preview.
Pixels are those of the 512x512 drawing; the game's origin is the middle of the lower left cell, y up, 256 px to a cell."""
import math
from pathlib import Path
X = lambda px: round((px-128)/256, 4); Y = lambda py: round((384-py)/256, 4)
LOOP = 3.2; n = lambda v: f'{v:.4f}'.rstrip('0').rstrip('.') if abs(v) > .00005 else '0'
def interp(x, xs, ys):
    for i in range(len(xs)-1):
        if x <= xs[i+1]: return ys[i]+(ys[i+1]-ys[i])*max(0, x-xs[i])/(xs[i+1]-xs[i])
    return ys[-1]
def track(name, pos=None, rot=None, col=None):
    o = [f'        <Track Handle="{name}">']
    if pos: o += ['            <Position Sample="Linear">'] + [f'                <Key Time="{n(t)}" X="{n(x)}" Y="{n(y)}" />' for t, x, y in pos] + ['            </Position>']
    if rot: o += ['            <Rotation Sample="Linear">'] + [f'                <Key Time="{n(t)}" Degrees="{n(d)}" />' for t, d in rot] + ['            </Rotation>']
    if col: o += ['            <Color Sample="Linear">'] + [f'                <Key Time="{n(t)}" A="{n(a)}" />' for t, a in col] + ['            </Color>']
    return o + ['        </Track>']
def moving(offset, span, f, rest, step):
    """Keys for a part that runs through f(u), u 0..1, during `span` of the loop from `offset`, and hides at `rest` otherwise."""
    pos, rot, col = [], [], []; N = round(LOOP/step)
    for i in range(N+1):
        t = i/N; u = ((t-offset) % 1)/span; x, y, d, a = f(u) if u < 1 else (*rest, 0, 0)
        pos.append((t*LOOP, (x-rest[0])/256, (rest[1]-y)/256)); rot.append((t*LOOP, -d)); col.append((t*LOOP, a))
    return pos, rot, col
clip = [f'    <AnimationClip Id="ReclaimerRunning" Duration="{LOOP}" Loop="false">']
turn = lambda s: [(LOOP*i/4, s*90*i) for i in range(5)]
clip += track('Roller Left', rot=turn(-1)) + track('Roller Right', rot=turn(1))
CR, SR = (228, 186), (228, 200)
for i in range(3):
    def f(u, i=i):
        shake = .3 < u < .95; y = interp(u, [0,.30,.42,1], [186,234,240,304]) + (1.6*math.sin(u*70) if shake else 0)
        return 228+(2.2*math.sin(u*90+i) if shake else 0), y, [8,-10,6][i]+14*math.sin(u*9+i), min(1, (1-u)/.16)
    clip += track(f'Scrap {i+1}', *moving((i/3-.10) % 1, .52, f, CR, .04))
S = ((.05,-46,40),(.17,40,44),(.30,-58,34),(.41,52,46),(.54,-38,42),(.66,60,34),(.78,-50,46),(.90,36,38))
# two shards take turns, so one sprite never has two flights at once
for k in range(2):
    N = round(LOOP/.04); pos, rot, col = [], [], []
    for i in range(N+1):
        t = i/N; x, y, d, a = *SR, 0, 0
        for t0, vx, h in S[k::2]:
            u = ((t-t0) % 1)/.15
            if u < 1: x, y, d, a = 228+vx*u, 262-3.2*h*u*(1-u)+56*u*u, 300*u, max(0, min(1, u*8, (1-u)*5))
        pos.append((t*LOOP, (x-SR[0])/256, (SR[1]-y)/256)); rot.append((t*LOOP, -d)); col.append((t*LOOP, a))
    clip += track(f'Shard {k+1}', pos, rot, col)
clip += ['    </AnimationClip>', '    <AnimationClip Id="ReclaimerRattle" Duration="0.32" Loop="false">']
clip += track('Hopper', pos=[(.32*i/16, round(math.sin(i/16*4*math.pi))/256, abs(math.sin(i/16*math.pi*2))/256) for i in range(17)]) + ['    </AnimationClip>']
clip += ['    <AnimationClip Id="ReclaimerScrap" Duration="0.05" Loop="false">']
for h in ('Scrap 1','Scrap 2','Scrap 3','Shard 1','Shard 2'):
    clip += [f'        <Track Handle="{h}">', '            <Enabled>', '                <Key Time="0" Enabled="false" />', '                <Key Time="0.05" Enabled="true" />', '            </Enabled>', '        </Track>']
clip += ['    </AnimationClip>']
def sprite(name, tex, px, size, order, full=False):
    head = f'        <Sprite{f" Name=\"{name}\"" if name else ""} W="{px}" H="{px}" ' + ('PivotX="0.25" PivotY="0.25" ' if full else '') + f'SizeX="{n(size)}" SizeY="{n(size)}" Layer="Devices" Order="{order}">'
    return head, tex
def out(name, tex, px, order, at=None):
    h, tx = sprite(name, tex, px, px/256, order, at is None); o = [h, f'            <TextureRef Id="Reclaimer.{tx}" />']
    if at: o.append(f'            <Position X="{n(X(at[0]))}" Y="{n(Y(at[1]))}" />')
    return o + ['        </Sprite>']
sp = out('', 'Well', 512, 0)
for i in range(3): sp += out(f'Scrap {i+1}', f'Scrap{i+1}', 64, 1, CR)
sp += out('Roller Left', 'Roller', 128, 2, (180,286)) + out('Roller Right', 'Roller', 128, 2, (276,286))
for i in range(2): sp += out(f'Shard {i+1}', 'Shard', 24, 3, SR)
sp += out('Glass', 'Glass', 512, 4) + out('Housing', 'Housing', 512, 5) + out('Hopper', 'Hopper', 512, 6)
tex = [f'    <Texture Id="Reclaimer.{t}" Path="Textures/{t}.png" />' for t in ('Well','Housing','Hopper','Roller','Scrap1','Scrap2','Scrap3','Shard','Glass')]
bind = lambda d, c: [f'        <Animation Driver="{d}">', '            <AnimSignalRef Id="Running" />', f'            <AnimationClipRef Id="{c}" />', '        </Animation>']
xml = f'''<?xml version="1.0" encoding="utf-8"?>
<!-- Written by tools/make_data.py. Change it there. -->
<Defs>
{chr(10).join(tex)}

    <SoundFile Id="Reclaimer.Working_ogg" Path="Sounds/ReclaimerWorking.ogg">
        <Loop/>
        <StartTime Min="0" Max="1" Mode="Ratio"/>
    </SoundFile>
    <Sound Id="Reclaimer.Working">
        <ChannelRef Id="DevicesChannel"/>
        <SpatialRef Id="DeviceSpatial"/>
        <SoundGroupRef Id="DeviceSoundGroup"/>
        <Volume Value="0.5"/>
        <FadeIn Time="0.4"/>
        <FadeOut Time="0.5"/>
        <SoundFileRef Id="Reclaimer.Working_ogg"/>
    </Sound>

{chr(10).join(clip)}

    <Reclaimer Id="Reclaimer.Machine" Skill="Salvage" Tier="2" Category="Device" WorkSpeed="1" Slots="6">
        <RunningSignalRef Id="Running" />
        <Exclude Rule="Block" />
        <Exclude Rule="Devices" />
        <Exclude Rule="Furniture" />
        <Placement Rule="FrameBelow" />
        <BasePowerUsage Value="2" />
        <ActivePowerUsage Value="10" />
        <DisplayName Value="Reclaimer" />
        <PrefabSummary>Shreds crafted gear, ammunition and materials, and gives back part of what they were made of. Right-click an item and choose Reclaim. A better Salvage skill gets more back. Needs power.</PrefabSummary>
{chr(10).join(sp)}
{chr(10).join(bind('Loop','ReclaimerRunning')+bind('Loop','ReclaimerRattle')+bind('Transition','ReclaimerScrap'))}
        <Sound Activity="Operating" Id="Reclaimer.Working" />
        <PowerLights>
            <Red X="{n(X(69.56))}" Y="{n(Y(393))}" />
            <Green X="{n(X(109.32))}" Y="{n(Y(393))}" />
        </PowerLights>
        <Colliders>
            <BoxCollider IsTrigger="true">
                <Offset X="0.5" Y="0.5" />
                <Size X="2" Y="2" />
            </BoxCollider>
        </Colliders>
        <PhysicsProperties Mass="1" Displacement="5" />
        <ResourceRequirement Quantity="8">
            <ThingRef Id="Steel"/>
        </ResourceRequirement>
        <ResourceRequirement Quantity="4">
            <ThingRef Id="SteelScrews"/>
        </ResourceRequirement>
        <ResourceRequirement Quantity="5">
            <ThingRef Id="CopperWire"/>
        </ResourceRequirement>
        <SalvageLootTableRef Id="SalvageIronCopper" />
        <Flammability CanBurn="false" />
        <InteractCells>
            <Cell X="0" Y="0" />
            <Cell X="1" Y="0" />
        </InteractCells>
    </Reclaimer>
</Defs>
'''
p = Path(__file__).parent.parent/'mod/Data/Reclaimer.xml'; p.write_text(xml, encoding='utf-8', newline='\n')
import xml.etree.ElementTree as ET; print('well-formed;', len(ET.parse(p).getroot()), 'definitions;', len(xml)//1024, 'KB')
