#!/usr/bin/env python3
"""python3 build.py <folder with Re4QuadRemake.csproj>          compile check of the real source
   python3 build.py <folder> --test                            also makes run/, the program that shot.sh and test.sh start"""
import os, re, shutil, subprocess, sys
K = os.path.dirname(os.path.abspath(__file__))
P = os.path.abspath(next(a for a in sys.argv[1:] if not a.startswith('--')))
if not os.path.exists(P + '/Re4QuadRemake.csproj') and os.path.exists(P + '/Re4QuadRemake/Re4QuadRemake.csproj'): P += '/Re4QuadRemake'
TEST = '--test' in sys.argv
API = '/usr/lib/mono/4.8-api'
W = K + '/work'; os.makedirs(W, exist_ok=True)
REFS = 'mscorlib System System.Core System.Drawing System.Windows.Forms System.Xml System.Data System.Xml.Linq System.Net.Http Microsoft.CSharp System.IO.Compression System.IO.Compression.FileSystem'.split()
CSC = ['mono', K + '/compiler/csc.exe', '-nologo', '-noconfig', '-nostdlib', '-langversion:7.3', '-nowarn:0618,0612,1591,0414,0169,0649,0108,0109,1573,1572,1587,0067,0168,0219'] \
    + ['-r:%s/%s.dll' % (API, r) for r in REFS] + ['-r:%s/libs/%s.dll' % (K, r) for r in ('Newtonsoft.Json', 'OpenTK', 'OpenTK.GLControl')]

def csc(args):
    out = subprocess.run(CSC + args, capture_output=True, text=True)
    text = out.stdout + out.stderr
    errors = [l for l in text.splitlines() if ' error ' in l or l.startswith('error')]
    if out.returncode and not errors: errors = [text.strip() or 'the compiler failed']
    return errors

def main():
    project = open(P + '/Re4QuadRemake.csproj', encoding='utf-8-sig').read()
    files = [f.replace('\\', '/') for f in re.findall('<Compile Include="([^"]+)"', project)]
    shared = P + '/third_party/CjClutter.ObjLoader.Loader/CjClutter.ObjLoader.Loader.projitems'
    if os.path.exists(shared):
        files += [os.path.relpath(os.path.dirname(shared), P) + '/' + f.replace('$(MSBuildThisFileDirectory)', '').replace('\\', '/')
                  for f in re.findall('Compile Include="([^"]+)"', open(shared, encoding='utf-8-sig').read())]
    missing = [f for f in files if not os.path.exists(P + '/' + f)]
    listed = {f.lower() for f in files}
    extra = [os.path.relpath(os.path.join(d, n), P) for d, _, names in os.walk(P + '/src') for n in names if n.endswith('.cs')]
    extra = [f for f in extra if f.lower() not in listed]
    print('in csproj but missing:', missing)
    print('in src but NOT in csproj:', extra)
    files = [f for f in files if f not in missing and not f.startswith('Properties/')]

    source = P
    if TEST:  # a copy: Mono has no such property grid colors, and the tests need the internal classes
        source = W + '/src_copy'; shutil.rmtree(source, ignore_errors=True)
        for f in files:
            os.makedirs(os.path.dirname(source + '/' + f), exist_ok=True)
            data = open(P + '/' + f, 'rb').read()
            if f.startswith('src/'):
                t = data.decode('utf-8-sig')
                t = t.replace('pg.DisabledItemForeColor = Color.White;', '')
                t = re.sub(r'(?m)^.*propertyGridObjs\.(SelectedItemWithFocus|DisabledItemForeColor|CanShowVisualStyleGlyphs|HelpBorderColor|ViewBorderColor|CategorySplitterColor)\w* = .*;.*$', '', t)
                if f == 'src/Program.cs':
                    names = ['Shot'] + [n[:-3] for n in os.listdir(K + '/tests') if n.endswith('.cs')]
                    t = re.sub(r'(?m)^namespace', ''.join('[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("%s")]\n' % n for n in names) + 'namespace', t, count=1)
                data = ('\ufeff' + t).encode('utf-8')
            open(source + '/' + f, 'wb').write(data)

    # Properties.Resources, made from the files in Resources
    used = sorted(set(re.findall(r'Properties\.Resources\.(\w+)', ''.join(open(P + '/' + f, encoding='utf-8', errors='ignore').read() for f in files))))
    images = {os.path.splitext(n)[0]: os.path.join(d, n) for d, _, names in os.walk(P + '/Resources') for n in names}
    lines = []
    for n in used:
        shader = 'Shader' in n or images.get(n, '').endswith(('.obj', '.frag', '.vert'))
        path = images.get(n) or images.get(re.sub('(Frag|Vert)$', '', n)) or ''
        lines.append('internal static %s %s => %s;' % (('byte[]', n, 'System.IO.File.ReadAllBytes(@"%s")' % path) if shader else ('System.Drawing.Bitmap', n, 'new System.Drawing.Bitmap(@"%s")' % path)))
        if not path: print('resource not found:', n)
    open(W + '/Res.cs', 'w').write('namespace Re4QuadExtremeEditor.Properties { internal static class Resources {\n' + '\n'.join(lines) + '\n} }')

    embedded = []
    for e in [e.replace('\\', '/') for e in re.findall('EmbeddedResource Include="([^"]+)"', project)]:
        if not os.path.exists(P + '/' + e): continue
        if e.endswith('.ttf'):
            if not TEST: embedded.append('"-res:%s/%s,Re4QuadExtremeEditor.%s"' % (P, e, e.replace('/', '.').replace(' ', '_')))
        elif not e.startswith('Properties/'):
            o = W + '/Re4QuadExtremeEditor.' + e[:-5].replace('/', '.') + '.resources'
            subprocess.run(['resgen', '-usesourcepath', P + '/' + e, o], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            if os.path.exists(o): embedded.append('"-res:%s,%s"' % (o, os.path.basename(o).replace('src.Forms.MainForm', 'MainForm')))
    open(W + '/files.rsp', 'w').write('\n'.join(['"%s/%s"' % (source, f) for f in files] + ['"%s/Res.cs"' % W, '"%s/stubs.cs"' % K] + embedded))
    exe = W + '/Re4QuadRemake.exe'
    errors = csc(['-t:exe', '-debug:portable', '-main:Re4QuadExtremeEditor.Program', '-out:' + exe, '@' + W + '/files.rsp'])
    print(len(errors), 'errors'); print('\n'.join(e.replace(source + '/', '') for e in errors[:40]))
    if errors: return 1
    if TEST: make_run(exe)
    return 0

def make_run(exe):
    fonts = os.path.expanduser('~/.local/share/fonts/quad'); os.makedirs(fonts, exist_ok=True)
    for d, _, names in os.walk(P + '/third_party'):
        for n in names:
            if n.endswith('.ttf'): shutil.copy(os.path.join(d, n), fonts)
    subprocess.run(['fc-cache', '-f', fonts], stderr=subprocess.DEVNULL)
    R = K + '/run'; shutil.rmtree(R, ignore_errors=True); os.makedirs(R)
    shutil.copy(exe, R); shutil.copy(exe[:-3] + 'pdb', R)
    for n in os.listdir(K + '/libs'): shutil.copy(K + '/libs/' + n, R)
    for top, name in ((P + '/Add-ons/data', 'data'), (P + '/Add-ons/lang', 'lang'), (P + '/Licenses', 'Licenses')):
        shutil.copytree(top, R + '/' + name)
        # The program writes paths like "data\x.json". On Linux that is one name with a backslash in it.
        for d, _, names in os.walk(top):
            rel = os.path.relpath(d, top)
            win = name + ('' if rel == '.' else '\\' + rel.replace('/', '\\'))
            for folder in (win, win + '\\'): os.makedirs(R + '/' + folder, exist_ok=True)
            for n in names:
                link = R + '/' + win + '\\' + n
                if not os.path.lexists(link): os.symlink(os.path.join(d, n), link)
    print('run/ is ready')

if __name__ == '__main__': sys.exit(main())
