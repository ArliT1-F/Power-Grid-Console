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

def_names = set(re.findall(r'GetNamed(?:SilentFail)?\("(EA_[A-Za-z0-9_]+)"\)', src))
used = {k for k in re.findall(r'"(EA_[A-Za-z0-9_]+)"', src) if not k.endswith('_') and k not in def_names}
for prefix, e, suffixes in [('EA_ConsoleStatus_', 'ConsoleStatus', ['']), ('EA_Tab_', 'ConsoleTab', ['']),
                            ('EA_Category_', 'DeviceCategory', ['']), ('EA_Generator_', 'GeneratorStatus', ['']),
                            ('EA_Trend_', 'BatteryTrend', ['']), ('EA_Check_', 'ControlCheck', ['']),
                            ('EA_Switch_', 'SwitchResult', ['']), ('EA_Alert_', 'PowerAlertType', ['', '_Desc']),
                            ('EA_Severity_', 'AlertSeverity', ['']), ('EA_RoomStatus_', 'RoomPowerStatus', ['']), ('EA_RoomStatusShort_', 'RoomPowerStatus', ['']), ('EA_Group_', 'DeviceGrouping', ['']), ('EA_VanillaAlert_', 'AlertSeverity', ['_Desc'])]:
    for v in enum(e):
        for s in suffixes: used.add(prefix + v + s)
for k in sorted(used - keys): fails.append('missing translation key ' + k)
for k in sorted(keys - used): fails.append('unused translation key ' + k)

for defs_file in glob.glob('Defs/**/*.xml', recursive=True):
    for td in ET.parse(defs_file).getroot().iter('ThingDef'):
        gd = td.find('graphicData')
        if gd is None or gd.find('texPath') is None: continue
        tex = gd.find('texPath').text
        cls = gd.find('graphicClass').text if gd.find('graphicClass') is not None else 'Graphic_Single'
        names = [f'{tex}_{r}' for r in ('north', 'east', 'south', 'west')] if cls == 'Graphic_Multi' else [tex]
        # Runtime texture variants requested through GraphicDatabase in code
        for suffix in re.findall(r'texPath \+ "(_[A-Za-z]+)"', src):
            if td.findtext('defName') == 'EA_CircuitBreaker' and suffix == '_Tripped': names.append(tex + suffix)
        if td.findtext('defName') == 'EA_StatusBeacon':
            names += [f'{tex}_{v}_{r}' for v in ['Off'] + enum('RoomPowerStatus') for r in ('north', 'east', 'south', 'west')]
        icon_path = td.findtext('uiIconPath')
        if icon_path: check(os.path.isfile(f'Textures/{icon_path}.png'), f'missing uiIcon {icon_path}.png')
        for n in names:
            check(os.path.isfile(f'Textures/{n}.png'), f'missing texture {n}.png ({td.findtext("defName")})')
        for ext in td.iter('li'):
            if ext.get('Class', '').startswith('EnergeticsApplied.'):
                cls_name = ext.get('Class').split('.', 1)[1]
                check(re.search(r'class ' + cls_name + r'\b', src) is not None, f'{td.findtext("defName")}: unknown class {cls_name}')
        if td.findtext('passability') == 'Impassable':
            fp = float(td.findtext('fillPercent') or 1)
            check(fp >= 1.0, f"{td.findtext('defName')}: Impassable needs fillPercent 1 (vanilla config error: can be shot/seen over)")
        tc = td.findtext('thingClass')
        if tc and tc.startswith('EnergeticsApplied.'):
            check(re.search(r'class ' + tc.split('.', 1)[1] + r'\b', src) is not None, f'unknown thingClass {tc}')
    for rr in ET.parse(defs_file).getroot().iter('RoomRoleDef'):
        wc = rr.findtext('workerClass')
        check(re.search(r'class ' + wc.split('.', 1)[1] + r'\b', src) is not None, f'unknown workerClass {wc}')
for tex in re.findall(r'ContentFinder<Texture2D>\.Get\("([^"]+)"', src):
    check(os.path.isfile(f'Textures/{tex}.png'), f'missing texture {tex}.png')
check(os.path.isfile('About/Preview.png'), 'missing About/Preview.png')

about = open('About/About.xml').read()
mod_version = re.search(r'<modVersion>([^<]+)</modVersion>', about).group(1)
proj_version = re.search(r'<Version>([^<]+)</Version>', open('Source/EnergeticsApplied/EnergeticsApplied.csproj').read()).group(1)
check(mod_version == proj_version, f'About modVersion {mod_version} != csproj Version {proj_version}')
check('<li>1.6</li>' not in about and '<v1.6>' not in open('LoadFolders.xml').read(), '1.6 is no longer supported')
for v in ('1.7',):
    check(f'<li>{v}</li>' in about, f'About.xml missing supportedVersion {v}')
    check(f'<v{v}>' in open('LoadFolders.xml').read(), f'LoadFolders missing v{v}')
check('Harmony' not in src and 'System.Reflection' not in src, 'no Harmony or reflection')
check('.PowerOn =' not in src, 'never writes CompPowerTrader.PowerOn')

for f in fails: print('FAIL:', f)
print(f'static checks: {len(fails)} failure(s), {len(keys)} keys')
sys.exit(1 if fails else 0)
