# 이름 여러 개 바꾸기 창 · 여러 개로 붙여넣기: 보이지 않는 데스크톱에서 단추를 눌러 실제 파일이 바뀌는지, 되돌리기, 막힌 파일, 두 언어 · 두 테마의 그림
#   python tests/gui/t_rename.py [main|copies|looks]
import sys,re
from gui import *
D_=os.path.join(DRV,'여행'); N=[0,0]; KINDS=set()
def ok(n,c,more=''):
    N[0 if c else 1]+=1; print('ok  ' if c else 'FAIL',n,'' if c else more)
def until(f,t=10,n=''):
    e=time.time()+t
    while time.time()<e:
        try:
            r=f()
            if r: return r
        except (OSError,IndexError): pass
        time.sleep(.08)
    ok('timeout '+n,False); return None
def files(d=None): return sorted(os.listdir(d or D_))
def go(theme='light',lang='ko',extra={},n=8):
    b={'theme':theme,'lang':lang,'tray.told':True,'tip.many':True}; b.update(extra)
    for _ in range(20):
        try: setup(b); break
        except OSError: time.sleep(.5)
    os.makedirs(D_); [open(os.path.join(D_,'IMG_%d.JPG'%i),'w').write(str(i)) for i in range(1,n+1)]; os.makedirs(os.path.join(D_,'하위')); open(os.path.join(D_,'하위','IMG_9 (복사본).JPG'),'w').write('9')
def btn(w,tx): c=[c for c in kids(w) if title(c)==tx and 'STATIC' not in cls(c).upper()]; ok('button '+tx,len(c)>0,[title(x) for x in kids(w) if title(x)][:70]); c and key(c[0],0x20) if c and tx in KINDS else c and click(c[0],rect(c[0])[2]//3,rect(c[0])[3]//2); time.sleep(.35)
def texts(w): return [title(c) for c in kids(w) if title(c)]
def has(w,t): return any(t in x for x in texts(w))
def win(a,t='이름 여러 개 바꾸기'): return until(lambda:[h for h in a.tops(150) if title(h)==t],15,'window '+t)[0]
def other(a,*no): return until(lambda:[h for h in a.tops(100) if h not in no],8,'dialog')[0]
def box(w,i): return edits(w)[i]
def table(w): return max([c for c in kids(w) if rect(c)[2]>300 and rect(c)[3]>200 and not [k for k in kids(c) if rect(k)[2]>100]],key=lambda c:rect(c)[2]*rect(c)[3])
def paths(): return ' '.join('"%s"'%os.path.join(D_,f) for f in files() if f.endswith('.JPG'))
def main():
    go(); a=App('--rename '+paths()); w=win(a); until(lambda:has(w,'8개 중 0개'),8,'loaded'); pic(w,'r-empty')
    btn(w,'글자 바꾸기'); e=edits(w); settext(e[0],'IMG_'); settext(e[1],'여행 '); btn(w,'번호 자릿수 맞추기'); btn(w,'확장자 바꾸기'); until(lambda:has(w,'8개 중 8개'),6,'preview'); e=[x for x in edits(w) if title(x)=='']; settext(e[0],'jpg'); time.sleep(.6); pic(w,'r-steps'); ok('nothing changed yet',files()[0]=='IMG_1.JPG'); btn(w,'이름 바꾸기'); until(lambda:files()[0]=='여행 001.jpg',8,'renamed'); ok('renamed',files()[:8]==['여행 %03d.jpg'%i for i in range(1,9)],files()); ok('says so',until(lambda:has(w,'8개의 이름을 바꿨습니다'),4,'message')); pic(w,'r-done')
    btn(w,'방금 바꾼 것 되돌리기'); until(lambda:files()[0]=='IMG_1.JPG',8,'undone'); ok('put back',files()[:8]==['IMG_%d.JPG'%i for i in range(1,9)],files()); time.sleep(.5)
    # a clash is shown and can't be run; removing the step makes it possible
    btn(w,'숫자만 남기기'); btn(w,'글자 지우기'); settext(edits(w)[0],'12345678'); btn(w,'적은 글자를 하나하나'); until(lambda:has(w,'문제 8개'),6,'problems'); pic(w,'r-bad'); btn(w,'이름 바꾸기'); time.sleep(.5); ok('a clash changes nothing',files()[0]=='IMG_1.JPG'); btn(w,'다음 문제로'); btn(w,'겹치면 뒤에 (2) 붙이기'); time.sleep(.8)
    # undo inside the window: back to no steps
    a.kill(); time.sleep(.5)
    # a file in use: everything stays, then without it
    go(n=5); a=App('--rename '+paths()); w=win(a); until(lambda:has(w,'5개 중 0개'),8,'loaded'); btn(w,'앞에 붙이기'); settext(edits(w)[0],'A_'); until(lambda:has(w,'5개 중 5개'),5,'preview'); k.CreateFileW.restype=C.c_void_p; hf=k.CreateFileW(C.c_wchar_p(os.path.join(D_,'IMG_3.JPG')),0x80000000,1,None,3,0,None); btn(w,'이름 바꾸기'); q=other(a,w); time.sleep(.5); pic(q,'r-busy'); ok('names the file in use',has(q,'IMG_3.JPG'),texts(q)); ok('all names as they were',files()[:5]==['IMG_%d.JPG'%i for i in range(1,6)],files()); btn(q,'이것만 빼고 바꾸기'); until(lambda:'A_IMG_5.JPG' in files(),8,'others'); time.sleep(.3); ok('the others are renamed',files()[:5]==['A_IMG_1.JPG','A_IMG_2.JPG','A_IMG_4.JPG','A_IMG_5.JPG','IMG_3.JPG'],files()); k.CloseHandle(C.c_void_p(hf))
    # closing the window ends the program; after a restart the history undoes it
    u.PostMessageW(w,0x10,0,0); until(lambda:a.code() is not None,10,'ends with its window'); import subprocess; r=subprocess.run([os.path.join(RUN,'SwiftHaul.exe'),'rename','--undo'],capture_output=True,env=dict(os.environ,**ENV)); time.sleep(.3); ok('undo after a restart',files()[:5]==['IMG_%d.JPG'%i for i in range(1,6)],(files(),r.stdout[-200:],r.stderr[-200:]))
def copies():
    import t_explore as E
    go('light',extra={'mode.start':'explore','tip.many':False,'fm.dropask':False}); a=App('--explore "%s"'%D_); h=until(lambda:E.wins(a),15,'explorer')[0]; time.sleep(2)
    def cmd(c): f=os.path.join(RUN,'cmd.txt'); open(f,'w',encoding='utf-8').write(c); u.PostMessageW(E.H(a),0x8056,0,h); until(lambda:not os.path.exists(f),8,c); time.sleep(.45)
    cmd('mark:IMG_1.JPG|IMG_2.JPG'); time.sleep(.5); pic(h,'c-tip'); ok('first time: a hint',has(h,'F2 = 이름 한꺼번에')); cmd('file.rename'); w=win(a); ok('F2 with several opens the window',until(lambda:has(w,'2개 중 0개'),6,'loaded')); ok('the hint is gone',not has(h,'F2 = 이름 한꺼번에')); u.PostMessageW(w,0x10,0,0); time.sleep(.6)
    cmd('mark:IMG_1.JPG'); cmd('clip.copy'); cmd('clip.paste'); until(lambda:'IMG_1 (2).JPG' in files(),8,'paste'); cmd('clip.paste'); cmd('clip.paste'); until(lambda:'IMG_1 (4).JPG' in files(),8,'again'); ok('pasting again and again',[f for f in files() if f.startswith('IMG_1')]==['IMG_1 (2).JPG','IMG_1 (3).JPG','IMG_1 (4).JPG','IMG_1.JPG'],files()); ok('no question came up',len(a.tops(150))==1,[title(x) for x in a.tops(150)])
    for _ in range(3): cmd('file.dup')
    until(lambda:'IMG_1 (7).JPG' in files(),8,'dup'); ok('duplicate three times',len([f for f in files() if f.startswith('IMG_1')])==7,files()); cmd('edit.undo'); until(lambda:len([f for f in files() if f.startswith('IMG_1')])==6,8,'undo'); ok('one undo takes one copy',True)
    cmd('mark:하위|IMG_2.JPG'); cmd('clip.copy'); cmd('clip.many'); q=other(a,h); time.sleep(.6); settext(edits(q)[0],'4'); time.sleep(.6); pic(q,'c-many'); ok('says how many',has(q,'8개를 만듭니다'),texts(q)); btn(q,'만들기'); until(lambda:os.path.isdir(os.path.join(D_,'하위 (4)')),8,'made'); time.sleep(.5); ok('four of each',len([f for f in files() if f.startswith('하위')])==5 and len([f for f in files() if f.startswith('IMG_2')])==5 and os.listdir(os.path.join(D_,'하위'))==['IMG_9 (복사본).JPG'],files()); cmd('edit.undo'); until(lambda:not os.path.isdir(os.path.join(D_,'하위 (1)')),8,'one step back'); ok('one undo takes all eight',len([f for f in files() if f.startswith(('하위','IMG_2'))])==2,files())
    pic(h,'c-end'); a.kill()
def looks():
    for th in ('light','dark'):
        for la in ('ko','en'):
            go(th,la,n=14); T=(lambda s:s) if la=='ko' else (lambda s:EN.get(s,s)); a=App('--rename '+paths()+' "%s"'%os.path.join(D_,'하위','IMG_9 (복사본).JPG')); w=win(a,T('이름 여러 개 바꾸기')); time.sleep(1.2); btn(w,T('괄호 안 지우기')); btn(w,T('글자 바꾸기')); e=edits(w); settext(e[0],'IMG_'); settext(e[1],'부산 여행 '); btn(w,T('날짜 · 시각 붙이기')); btn(w,T('번호 자릿수 맞추기')); time.sleep(.9); pic(w,'l-rename-%s-%s'%(th,la)); btn(w,T('글로 고치기…')); q=other(a,w); time.sleep(.5); pic(q,'l-text-%s-%s'%(th,la)); u.PostMessageW(q,0x10,0,0); time.sleep(.5); u.SetWindowPos(w,None,0,0,640,520,0x16); time.sleep(.7); pic(w,'l-narrow-%s-%s'%(th,la)); a.kill(); time.sleep(.5)
KINDS|=set(re.findall(r'Title = "([^"]+)"',open(os.path.join(ROOT,'src','Ren','Steps.cs'),encoding='utf-8').read())); EN={l.split('\t')[0]:l.rstrip('\r\n').split('\t')[1] for l in open(os.path.join(ROOT,'src','i18n_en.tsv'),encoding='utf-8-sig') if '\t' in l}
KINDS|=set(EN.get(x,x) for x in list(KINDS))
if __name__=='__main__':
    for n,f in (('main',main),('copies',copies),('looks',looks)):
        if len(sys.argv)<2 or n in sys.argv[1:]: f()
    print('ok %d fail %d'%tuple(N))
