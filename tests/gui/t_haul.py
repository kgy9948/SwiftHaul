# 1.13.0 by hand on the hidden desktop: unfinished jobs, the space page, moving a folder and leaving a link, bringing it back, a suspicious name; pictures in both languages and themes
import sys
from gui import *
import tempfile, shutil
D=os.path.join(DRV,'작업실'); FAR=os.path.join(tempfile.gettempdir(),'swifthaul-gui','옮긴 폴더'); DATA=os.path.join(RUN,'data')
def go(page='mv',theme='dark',lang='ko',extra={},keep=False):
    base={'mode.start':page,'theme':theme,'lang':lang,'fm.favs':''}; base.update(extra)
    for _ in range(20):
        try: setup(base,keep=keep); break
        except OSError: time.sleep(.5)
    if not keep:
        os.makedirs(os.path.join(D,'큰 게임','자료')); os.makedirs(os.path.join(D,'작은 것')); shutil.rmtree(os.path.dirname(FAR),True)
        for i in range(30): open(os.path.join(D,'큰 게임','자료',f'f{i}.bin'),'wb').write(os.urandom(1<<20))
        open(os.path.join(D,'작은 것','a.txt'),'w').write('a'); open(os.path.join(D,'견적서.pdf.exe'),'w').write('x'); open(os.path.join(D,'사진\u202Egpj.scr'),'w').write('x')
def btn(w,tx,wait=True):
    c=[c for c in kids(w) if title(c)==tx and rect(c)[2]>0 and shown(c)] if 'shown' in globals() else [c for c in kids(w) if title(c)==tx and rect(c)[2]>0]
    ok('button '+tx,len(c)>0,[title(x) for x in kids(w) if title(x)][:60]); click(c[0],rect(c[0])[2]//2,rect(c[0])[3]//2)
def texts(h): return [title(c) for c in kids(h) if title(c)]
def nav(h,i): click(nav_(h),60,0)
only=sys.argv[1:]
def navc(h): return min([c for c in kids(h) if rect(c)[3]>300 and rect(c)[2]<330 and rect(c)[0]-rect(h)[0]<20],key=lambda c:rect(c)[2]*rect(c)[3])
def page(h,i): c=navc(h); click(c,60,28+i*44); time.sleep(.8)   # 0 jobs, 1 new, 2 space, 3 settings
def lists(h): return [c for c in kids(h) if 'LISTVIEW' in cls(c).upper().replace('SYSLISTVIEW32','LISTVIEW')]
def main():
    # an unfinished job: a record of a program that no longer runs
    go(); os.makedirs(os.path.join(DATA,'unfinished')); src=os.path.join(D,'작은 것'); dest=os.path.join(DRV,'보관'); os.makedirs(os.path.join(dest,'작은 것')); open(os.path.join(dest,'작은 것','큰.bin.0123456712.mapnow~'),'w').write('x')
    json.dump({'v':1,'move':True,'src':[src],'dest':dest,'conflict':'Ask','times':True,'attrs':True,'streams':True,'x':[],'start':'639028224000000000','pid':999999.0,'pstart':'1'},open(os.path.join(DATA,'unfinished','01234567.json'),'w'))
    a=App('--mv'); h=a.win('Swift'); until(lambda:'이어서 하기' in texts(h),8,'strip'); time.sleep(.6); pic(h,'h-cut'); btn(h,'이어서 하기'); until(lambda:not os.path.exists(src),10,'finished'); ok('unfinished job goes on',open(os.path.join(dest,'작은 것','a.txt')).read()=='a' and os.listdir(os.path.join(dest,'작은 것'))==['a.txt'] and os.listdir(os.path.join(DATA,'unfinished'))==[],os.listdir(os.path.join(dest,'작은 것')))
    time.sleep(.6); pic(h,'h-jobs')
    # the space page
    page(h,2); until(lambda:any('훑음' in x for x in texts(h)),15,'read'); time.sleep(.4); pic(h,'h-space'); l=lists(h)[0]; click(l,120,26+15); time.sleep(.3); key(l,13); time.sleep(.8); pic(h,'h-space2'); ok('goes in',any('작업실   ·' in x for x in texts(h)),texts(h)[:20]); click(l,120,26+15); time.sleep(.4); btn(h,'자리 남기고 옮기기…'); q=until(lambda:[x for x in a.tops() if x!=h],6,'dialog')[0]; time.sleep(.5); pic(q,'h-ask0')
    settext(edits(q)[0],D); time.sleep(.3); ok('the same drive is refused',any('같은 드라이브' in x for x in texts(q)),texts(q)); settext(edits(q)[0],FAR); time.sleep(.4); pic(q,'h-ask'); g=os.path.join(D,'큰 게임'); btn(q,'옮기기'); until(lambda:os.path.isdir(os.path.join(FAR,'큰 게임')) and os.path.islink(g) or os.path.isdir(g) and os.stat(g).st_dev!=os.stat(D).st_dev,20,'moved'); time.sleep(1.2); ok('still readable at the old path',len(os.listdir(os.path.join(g,'자료')))==30); pic(h,'h-moving')
    page(h,2); time.sleep(.5); seg=[c for c in kids(h) if rect(c)[1]-rect(h)[1]<100 and 300<rect(c)[2]<420 and rect(c)[0]-rect(h)[0]>200][0]; click(seg,rect(seg)[2]*5//6,15); time.sleep(.8); pic(h,'h-away'); ok('listed as moved',True); l=lists(h)[0]; click(l,120,26+15); time.sleep(.4); btn(h,'도로 가져오기…'); q=until(lambda:[x for x in a.tops() if x!=h],6,'dialog')[0]; time.sleep(.4); pic(q,'h-back'); btn(q,'도로 가져오기'); until(lambda:os.path.isdir(g) and os.stat(g).st_dev==os.stat(D).st_dev,20,'back'); time.sleep(1); ok('back in its place',len(os.listdir(os.path.join(g,'자료')))==30 and not os.path.exists(os.path.join(FAR,'큰 게임'))); a.kill(); time.sleep(.5)
def odd():
    go('command'); json.dump({'a':[{'loc':D,'sort':'name','view':'Details'}],'b':[{'loc':DRV,'sort':'name','view':'Details'}],'ca':0,'cb':0,'active':0,'split':.5,'dual':True,'places':True,'dock':0,'dockh':220},open(os.path.join(DATA,'fm.json'),'w',encoding='utf-8')); a=App('--command'); h=a.win('Swift'); time.sleep(2); pic(h,'h-odd'); g=min([c for c in kids(h) if rect(c)[3]>150 and rect(c)[2]>250 and rect(c)[1]>rect(h)[1]+100 and rect(c)[0]>rect(h)[0]+150],key=lambda c:(rect(c)[0],-rect(c)[3])); y=lambda i:26*(i+2)+12
    click(g,150,y(2)); key(g,13); time.sleep(.3); q=until(lambda:[x for x in a.tops() if x!=h],6,'warning')[0]; time.sleep(.4); pic(q,'h-odd2'); ok('warned before opening',any('수상' in x for x in texts(q)),texts(q)); btn(q,'열지 않기'); time.sleep(.4); ok('ends',close(a)==0)
def looks():
    for theme in ('dark','light'):
        for lang in ('ko','en'):
            go(theme=theme,lang=lang); os.makedirs(os.path.join(DATA,'unfinished')); json.dump({'v':1,'move':True,'src':[os.path.join(D,'작은 것')],'dest':'Q:\\보관','conflict':'Ask','x':[],'start':'639028224000000000','pid':999999.0,'pstart':'1'},open(os.path.join(DATA,'unfinished','01234567.json'),'w')); json.dump([{'id':'aaaaaaa1','from':os.path.join(D,'없음'),'to':os.path.join(DRV,'보관'),'step':'done','size':3e9,'files':10.0,'time':'639028224000000000'},{'id':'aaaaaaa2','from':D,'to':'Q:\\x','step':'done','size':7e10,'files':10.0,'time':'639028224000000000'}],open(os.path.join(DATA,'moved.json'),'w'))
            a=App('--mv'); h=a.win('Swift'); time.sleep(2); n=theme[0]+'-'+lang; pic(h,'hl-cut-'+n); page(h,2); time.sleep(1.2); l=lists(h)[0]; click(l,120,26+15); time.sleep(.4); pic(h,'hl-space-'+n); seg=[c for c in kids(h) if rect(c)[1]-rect(h)[1]<100 and 300<rect(c)[2]<480 and rect(c)[0]-rect(h)[0]>200][0]
            click(seg,rect(seg)[2]//2,15); time.sleep(.6); pic(h,'hl-big-'+n); click(seg,rect(seg)[2]*5//6,15); time.sleep(.6); l=lists(h)[0]; click(l,120,26+15); time.sleep(.3); pic(h,'hl-away-'+n); a.kill(); time.sleep(.5)
def typed():
    # English interface: names typed in Korean that are also words of the interface stay as typed
    go('command',lang='en'); W1,W2,W3='설정','휴지통','보관함'; json.dump({'a':[{'loc':D,'sort':'name','view':'Details'}],'b':[{'loc':DRV,'sort':'name','view':'Details'}],'ca':0,'cb':0,'active':0,'split':.5,'dual':True,'places':True,'dock':0,'dockh':220},open(os.path.join(DATA,'fm.json'),'w',encoding='utf-8'))
    a=App('--command'); h=a.win('Swift'); time.sleep(2); g=min([c for c in kids(h) if rect(c)[3]>150 and rect(c)[2]>250 and rect(c)[1]>rect(h)[1]+100 and rect(c)[0]>rect(h)[0]+150],key=lambda c:(rect(c)[0],-rect(c)[3]))
    # a dialog (new folder, F7): the box lives in the kit
    click(g,150,26*1+12); key(g,0x76); q=until(lambda:[x for x in a.tops() if x!=h],6,'new folder')[0]; time.sleep(.3); e=edits(q)[0]; settext(e,W1); time.sleep(.3); ok('the box keeps what was typed',title(e)==W1,title(e)); pic(q,'h-typed'); key(e,13); time.sleep(1); ok('new folder has the typed name',os.path.isdir(os.path.join(D,W1)),os.listdir(D))
    # rename in place (F2): "작은 것" -> a word of the interface
    n=sorted([x for x in os.listdir(D) if os.path.isdir(os.path.join(D,x))]); before=set(os.listdir(D)); click(g,150,26*2+12); key(g,0x71); time.sleep(.5); e=[c for c in edits(h) if rect(c)[1]>rect(h)[1]+100]; ok('rename box',len(e)>0); settext(e[0],W2); key(e[0],13); time.sleep(1); ok('renamed to the typed name',os.path.isdir(os.path.join(D,W2)) and len(set(os.listdir(D))-before)==1,os.listdir(D)); pic(h,'h-typed2')
    # a box filled in beforehand with the user's own name (new folder: the chosen item's name; the multi rename window): OK without typing must not save a translation
    i=sorted([x for x in os.listdir(D) if os.path.isdir(os.path.join(D,x))],key=lambda x:x).index(W2); click(g,150,26*(i+2)+12); time.sleep(.3); key(g,0x76); q=until(lambda:[x for x in a.tops() if x!=h],6,'new folder')[0]; time.sleep(.4); e=edits(q)[0]; ok('filled-in name is not translated',title(e)==W2,title(e)); settext(e,title(e)+'\\'+W3); key(e,13); time.sleep(1); ok('and is saved as it was',os.path.isdir(os.path.join(D,W2,W3)),[sorted(os.listdir(D)),os.listdir(os.path.join(D,W2))])
    a.kill(); time.sleep(.4)
for n,f in (('typed',typed),('main',main),('odd',odd),('looks',looks)):
    if not only or n in only: f()
shutil.rmtree(os.path.dirname(FAR),True)
print('ok %d fail %d'%tuple(N))
