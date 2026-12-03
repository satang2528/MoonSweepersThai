OUT='../../MoonSweepersThai/BepInEx/plugins/MoonSweepersThai'
import json,glob,re,ctypes,sys
tmpl=json.load(open('template.json',encoding='utf-8'))
th={}
for f in sorted(glob.glob('th_*.tsv')):
    for line in open(f,encoding='utf-8'):
        line=line.rstrip('\n')
        if not line: continue
        i,t=line.split('\t',1)
        th[int(i)]=t
missing=[i for i in range(len(tmpl)) if i not in th]
print('missing',missing[:20],len(missing))
# validate placeholders/tags/escapes
tok=re.compile(r'\{[^}]*\}|<[^>]+>|\n|\\"|\$')
bad=0
for i,e in enumerate(tmpl):
    a=sorted(tok.findall(e['id'])); b=sorted(tok.findall(th.get(i,'')))
    if a!=b: bad+=1; print('MISMATCH',i,a,b)
print('bad',bad)
from pythainlp.tokenize import word_tokenize
ZW='​'
THAI=re.compile('[฀-๿]')
def seg_run(s):
    res=''
    for w in word_tokenize(s,engine='newmm',keep_whitespace=True):
        if res and THAI.match(res[-1]) and THAI.match(w[0]): res+=ZW
        res+=w
    return res
# TMP has no Thai mark-to-mark positioning: a tone mark over an upper vowel (or before sara am)
# would sit on top of it and vanish. Lift those tone marks with a rich-text vertical offset.
UPPER='ัิีึื็ํ'
TONE='่้๊๋์'
def lift(t):
    t=re.sub('(['+UPPER+'])(['+TONE+'])',lambda m:m.group(1)+'<voffset=0.2em>'+m.group(2)+'</voffset>',t)
    t=re.sub('(['+TONE+'])(ำ)',lambda m:'<voffset=0.2em>'+m.group(1)+'</voffset>'+m.group(2),t)
    return t
def seg(text):
    # only segment Thai runs outside tags/placeholders
    parts=re.split(r'(\{[^}]*\}|<[^>]+>|\n|\\")',text)
    return ''.join(p if (i%2==1) else lift(re.sub(r'[\u0e00-\u0e7f]+',lambda m:seg_run(m.group(0)),p)) for i,p in enumerate(parts))
def esc(s): return s  # translations already written in PO-escaped form (\n, \")
head='# Moon Cleaners: thai (Thai fan translation mod).\n'
blocks=[head]
for i,e in enumerate(tmpl):
    b=''.join('#: %s\n'%r for r in e['ref'])
    if e['ctx'] is not None: b+='msgctxt "%s"\n'%e['ctx']
    b+='msgid "%s"\nmsgstr "%s"\n'%(e['id'],seg(th[i]))
    blocks.append(b)
po='\n'.join(blocks)
open(OUT+'/thai.po','w',encoding='utf-8',newline='\n').write(po)
for n in ['IntroSlides','PlayerContract']:
    t=open('%s.thai.md'%n,encoding='utf-8').read()
    t='\n'.join(lift(re.sub(r'[\u0e00-\u0e7f]+',lambda m:seg_run(m.group(0)),l)) for l in t.split('\n'))
    open(OUT+'/%s.thai.md'%n,'w',encoding='utf-8',newline='\n').write(t)
print('ok', len(po), po.count(ZW))
sample=seg('ไปเอาแปรงสีฟันของคุณที่ผนังเสบียง')+' / '+seg('ถืออุปกรณ์ทำความสะอาดเพื่อเก็บฝุ่นเข้าถังของมัน')+' / '+seg('ยินดีต้อนรับสู่แผนกพื้นผิวดวงจันทร์')
print(sample.replace(ZW,'|').encode('unicode_escape')[:0], len(sample.split(ZW)))

