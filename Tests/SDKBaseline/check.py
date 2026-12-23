#!/usr/bin/env python3
"""Read-only static comparison of Unity Demo SDK entry points. Python 3 stdlib only."""
import argparse
from collections import Counter
from pathlib import Path
import re
import sys

HERE = Path(__file__).resolve().parent
BASELINE = HERE / 'baseline.txt'


def read(path):
    return path.read_text(encoding='utf-8-sig')


def guid(meta):
    return re.search(r'^guid: (\w+)', read(meta), re.M)[1]


def field(block, name):
    value = re.search(r'^  ' + name + r':[ \t]*(.*)$', block, re.M)
    return value[1].strip() if value else ''


def file_id(value):
    match = re.search(r'fileID: (-?\d+)', value)
    return match[1] if match else '0'


def script_guid(value):
    match = re.search(r'guid: (\w+)', value)
    return match[1] if match else ''


def asset_rows(root, asset, scripts, handlers):
    """Resolve local Unity file IDs even when a record has no m_TargetAssemblyTypeName."""
    path = asset.relative_to(root / 'Assets').as_posix()
    yield 'Asset', path, guid(Path(str(asset) + '.meta'))
    blocks = dict(re.findall(r'^--- !u!\d+ &(-?\d+).*?\n(.*?)(?=^--- !u!|\Z)', read(asset), re.M | re.S))

    # Resolve parents via Transform and RectTransform references. A disabled ancestor
    # can remove a menu even if every child still has the same serialized events.
    parents = {}
    for block in blocks.values():
        if '\n  m_Father:' in block:
            parent = blocks.get(file_id(field(block, 'm_Father')), '')
            parents[file_id(field(block, 'm_GameObject'))] = file_id(field(parent, 'm_GameObject'))

    def hierarchy(block):
        go = file_id(field(block, 'm_GameObject'))
        names = []
        seen = set()
        while go != '0' and go not in seen:
            seen.add(go)
            node = blocks.get(go, '')
            names.append(field(node, 'm_Name') + ('[off]' if field(node, 'm_IsActive') == '0' else ''))
            go = parents.get(go, '0')
        return '/'.join(reversed(names))

    def component(block):
        key = script_guid(field(block, 'm_Script'))
        return scripts.get(key, key)

    for ident, block in blocks.items():
        if script_guid(field(block, 'm_Script')) in scripts:
            yield 'Component', path, hierarchy(block), component(block), 'enabled=' + field(block, 'm_Enabled')
        if 'm_MethodName:' not in block:
            continue
        for field_name, calls in re.findall(r'^  (\w+):\n    m_PersistentCalls:\n(.*?)(?=^  \S|\Z)', block, re.M | re.S):
            for target, method, mode, state in re.findall(
                    r'- m_Target: (\{[^\n]+\})\n(?: +m_TargetAssemblyTypeName:.*?\n)?'
                    r' +m_MethodName: *(\w+)\n +m_Mode: (\d+).*?m_CallState: (\d+)', calls, re.S):
                target_id = file_id(target)
                external = script_guid(target)
                if external:
                    receiver = 'asset:' + scripts.get(external, external)
                elif target_id == '0':
                    receiver = 'null'
                else:
                    script = component(blocks.get(target_id, ''))
                    receiver = script + '@' + target_id
                    if (script, method) in handlers:
                        yield 'EventHandler', path, script + '.' + method + '()'
                yield ('UnityEvent', path, hierarchy(block) + '@' + ident, field_name, receiver + '.' + method,
                       'mode=' + mode, 'state=' + state)


def strip_comments(text):
    # Preserve URLs and interpolated strings (e.g. MetaInfo contains SDK calls).
    tokens = r'@"(?:""|[^"])*"|"(?:\\.|[^"\\\n])*"|//[^\n]*|/\*.*?\*/'
    return re.sub(tokens, lambda m: ' ' if m[0].startswith('/') else m[0], text, flags=re.S)


def api_rows(text):
    table = re.search(r'\bAPIs\s*=\s*new Dictionary.*?\{(.*?)\};', text, re.S)
    if not table:
        return
    guards = []
    for line in table[1].splitlines():
        line = line.strip()
        if line.startswith('#if '):
            guards.append(''.join(line[4:].split()))
        elif line == '#endif':
            guards.pop()
        elif line.startswith('{'):
            key = re.search(r'"(\w+)"', line)[1]
            if re.search(r'\bvoid\s+' + key + r'\s*\(\s*\)', text):
                yield 'Reflection', key, '/'.join(guards) or 'all'


def source_rows(path, text):
    # Match named handlers, inline callbacks and the exact share target per button.
    for receiver, listener in re.findall(
            r'([\w.]+)\.AddListener\(\s*(?:\([^)]*\)\s*=>\s*)?'
            r'(\{|Share\(ShareTarget\.\w+(?:,\s*ShareScene\.\w+)?\)|[\w.]+)', text):
        yield 'AddListener', path, receiver, 'lambda' if listener == '{' else listener
    for method, event in re.findall(
            r'\[EventSystem\.BindEvent\]\s*(?:(?:public|private|protected|internal|static)\s+)*'
            r'void\s+(\w+)\s*\(\s*(\w+)', text):
        yield 'BindEvent', path, method, event
    for phase, method in re.findall(
            r'\[RuntimeInitializeOnLoadMethod\(RuntimeInitializeLoadType\.(\w+)\)\]\s*'
            r'(?:(?:public|private|internal)\s+)?static\s+void\s+(\w+)', text):
        yield 'Initialize', path, phase, method
    for prefab in re.findall(r'\[ViewPrefab\("([\w/]+)"\)\]', text):
        yield 'ViewPrefab', path, prefab
    for hook in re.findall(r'\b(?:EventSystem\.(?:Register|UnRegister)\(this\)|'
                           r'\w+\.\w+\s*\+=\s*On\w+|void\s+(?:OnGUI|OnPointerClick)\()', text):
        yield 'Hook', path, hook.strip().replace('void ', '').rstrip('(')

    references = re.findall(r'\b(?:ComboSDK|GameClient|HttpDns|TDAnalytics|SentrySdk|Feature|'
                            r'ErrorCode|ShareTarget|ShareScene|ShowAdStatus|GameUrl)\.(?:SeayooAccount\.)?\w+', text)
    if path.endswith('/ProductManager.cs'):
        # Compatibility with packages predating these two SDK constants.
        if re.search(r'Enum\.TryParse<Feature>\(\s*"REDEEM_APP_STORE_OFFER_CODE"', text):
            references.append('Feature.REDEEM_APP_STORE_OFFER_CODE')
        if re.search(r'\.Code\s*==\s*"FEATURE_UNAVAILABLE"', text):
            references.append('ErrorCode.FeatureUnavailable')
    for call in references:
        yield 'Member', path, call
    if path.endswith('/APIStatusController.cs'):
        yield from api_rows(text)


def inventory(root):
    assets = root / 'Assets'
    scripts = {}
    sources = {}
    for folder in [assets / 'Scripts', assets / 'Unity-Logs-Viewer' / 'Reporter']:
        for path in folder.rglob('*.cs'):
            meta = Path(str(path) + '.meta')
            if meta.is_file():
                scripts[guid(meta)] = path.stem
            if folder.name == 'Scripts':
                sources[path.relative_to(folder).as_posix()] = strip_comments(read(path))

    handlers = {(Path(path).stem, name) for path, text in sources.items()
                for name in re.findall(r'\bpublic\s+void\s+(\w+)\s*\(\s*\)', text)}
    settings = read(root / 'ProjectSettings' / 'EditorBuildSettings.asset')
    for scene, key in re.findall(r'- enabled: 1\s+path: (.+)\n\s+guid: (\w+)', settings):
        yield 'BuildScene', scene, key
    for asset in [*(assets / 'Scenes').glob('*.unity'), *(assets / 'Resources' / 'Prefabs').glob('*.prefab')]:
        yield from asset_rows(root, asset, scripts, handlers)
    for path, text in sources.items():
        yield from source_rows(path, text)

    # Manual and in-game ads now share RewardedAd. Verify both ends of the manual call.
    manual = 'Components/Controllers/AdManager.cs'
    manager = sources.get(manual, '')
    bridge = sources.get('Adventure/Integration/RewardedAd.cs', '')
    if 'new RewardedAd(' in manager and 'manualAd.Show(' in manager and 'ComboSDK.ShowAd(' in bridge:
        yield 'Member', manual, 'ComboSDK.ShowAd'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, default=HERE.parents[1], help='Unity project directory')
    parser.add_argument('--snapshot', action='store_true', help='print inventory instead of checking')
    args = parser.parse_args()
    current = Counter(' | '.join(row) for row in inventory(args.root.resolve()))
    if args.snapshot:
        for row in sorted(current.elements()):
            print(row)
        return 0

    expected = Counter(read(BASELINE).splitlines())
    if not expected:
        raise ValueError('Baseline is empty')
    missing = expected - current
    totals = Counter(line.split(' | ')[0] for line in expected.elements())
    print('SDK baseline: ' + ', '.join(f'{k}={v}' for k, v in sorted(totals.items())))
    for row, count in sorted(missing.items()):
        print(f'MISSING x{count}: {row}', file=sys.stderr)
    if missing:
        return 1
    print(f'All {sum(expected.values())} baseline entries found. Device and channel behaviors require runtime testing.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
