#!/usr/bin/env python3
"""Offline hygiene checks: XML parses, every translation key used exists, every key exists only once,
textures referenced by defs/code exist for all rotations, version metadata is consistent."""
import glob, os, re, sys, xml.etree.ElementTree as ET
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)
fails = []
def check(ok, msg):
    if not ok: fails.append(msg)

for p in glob.glob('**/*.xml', recursive=True):
    if '/bin/' in p or '/obj/' in p: continue
    try: ET.parse(p)
    except ET.ParseError as e: fails.append(f'{p}: {e}')

keyed = 'Languages/English/Keyed/EnergeticsApplied.xml'
tags = [c.tag for c in ET.parse(keyed).getroot()]
check(len(tags) == len(set(tags)), 'duplicate translation keys')
keys = set(tags)
src = ''.join(open(p, encoding='utf-8').read() for p in glob.glob('Source/**/*.cs', recursive=True) if '/obj/' not in p and '/bin/' not in p)

def enum(name):
    m = re.search(r'enum ' + name + r'\s*\{([^}]*)\}', src)
    body = re.sub(r'///.*|//.*', '', m.group(1))
    return [re.sub(r'\s*=.*', '', x).strip() for x in body.split(',') if re.sub(r'\s*=.*', '', x).strip()]

used = {k for k in re.findall(r'"(EA_[A-Za-z0-9_]+)"', src) if not k.endswith('_')}
for prefix, e, suffixes in [('EA_ConsoleStatus_', 'ConsoleStatus', ['']), ('EA_Tab_', 'ConsoleTab', ['']),
                            ('EA_Category_', 'DeviceCategory', ['']), ('EA_Generator_', 'GeneratorStatus', ['']),
                            ('EA_Trend_', 'BatteryTrend', ['']), ('EA_Check_', 'ControlCheck', ['']),
                            ('EA_Switch_', 'SwitchResult', ['']), ('EA_Alert_', 'PowerAlertType', ['', '_Desc']),
                            ('EA_Severity_', 'AlertSeverity', ['']), ('EA_VanillaAlert_', 'AlertSeverity', ['_Desc'])]:
    for v in enum(e):
        for s in suffixes: used.add(prefix + v + s)
for k in sorted(used - keys): fails.append('missing translation key ' + k)
for k in sorted(keys - used): fails.append('unused translation key ' + k)

for tex in re.findall(r'<texPath>([^<]+)</texPath>', open('Defs/ThingDefs_Buildings/Buildings_PowerConsole.xml').read()):
    for rot in ('north', 'east', 'south', 'west'):
        check(os.path.isfile(f'Textures/{tex}_{rot}.png'), f'missing texture {tex}_{rot}.png')
for tex in re.findall(r'ContentFinder<Texture2D>\.Get\("([^"]+)"', src):
    check(os.path.isfile(f'Textures/{tex}.png'), f'missing texture {tex}.png')
check(os.path.isfile('About/Preview.png'), 'missing About/Preview.png')

about = open('About/About.xml').read()
mod_version = re.search(r'<modVersion>([^<]+)</modVersion>', about).group(1)
proj_version = re.search(r'<Version>([^<]+)</Version>', open('Source/EnergeticsApplied/EnergeticsApplied.csproj').read()).group(1)
check(mod_version == proj_version, f'About modVersion {mod_version} != csproj Version {proj_version}')
for v in ('1.6', '1.7'):
    check(f'<li>{v}</li>' in about, f'About.xml missing supportedVersion {v}')
    check(f'<v{v}>' in open('LoadFolders.xml').read(), f'LoadFolders missing v{v}')
check('Harmony' not in src and 'System.Reflection' not in src, 'no Harmony or reflection')
check('.PowerOn =' not in src, 'never writes CompPowerTrader.PowerOn')

for f in fails: print('FAIL:', f)
print(f'static checks: {len(fails)} failure(s), {len(keys)} keys')
sys.exit(1 if fails else 0)
