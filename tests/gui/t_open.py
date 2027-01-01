# 1.12.0 on the hidden desktop: folders from outside (SwiftOpen: question, tabs, files, fallback to a made-up explorer), the mode used last, taking over windows (made-up explorer windows).
#   Registry = a file of its own (SWIFT_TEST_HIVE); nothing is registered on the PC.  python tests/gui/t_open.py   (build bin\dev and bin\tests first)
from gui import *
import threading,subprocess
T_=os.path.join(ROOT,'bin','tests','CmdrTests.exe'); HIVE=os.path.join(RUN,'hive.dat'); STUB=os.path.join(RUN,'stub'); SHELL=os.path.join(RUN,'shell.txt'); OD=os.path.join(RUN,'data','open','SwiftHaul'); SO=os.path.join(OD,'SwiftOpen.exe')
E_={'SWIFT_TEST_HIVE':HIVE,'SWIFT_TEST_EXPLORER':T_,'SWIFT_STUB':STUB}
def sweep():   # only the copy in this test's own folder (SwiftOpen starts it, so it is not one of ours by handle)
    subprocess.run(['powershell','-NoProfile','-Command',"Get-CimInstance Win32_Process -Filter \"Name='SwiftHaul.exe' or Name='SwiftOpen.exe'\" | ? { $_.ExecutablePath -like '%s\\*' } | %% { Stop-Process -Id $_.ProcessId -Force }"%RUN],creationflags=0x08000000)
atexit.register(sweep)
def fresh(**s):
    sweep()
    for _ in range(30):
        try: setup(s); break
        except OSError: time.sleep(.4)
    os.makedirs(STUB); drive()
def sets(): return json.load(open(os.path.join(RUN,'data','settings.json'),encoding='utf-8'))
def put(**s): p=os.path.join(RUN,'data','settings.json'); j=sets(); j.update(s); [j.pop(x) for x in [x for x in j if j[x] is None]]; json.dump(j,open(p,'w',encoding='utf-8'),ensure_ascii=False)
def cli(args): a=Proc('"%s\\SwiftHaul.exe" %s'%(RUN,args),RUN,os.path.join(RUN,'out.txt'),dict(ENV,**E_)); ALL.append(a); until(lambda:a.code() is not None,20,'cli '+args); return a.code()
def so(args,cwd=None): e=dict(ENV); e.update(E_); p=Proc('"%s" %s'%(SO,args),RUN,None,e); ALL.append(p); p.t=time.time(); return p
def wait(p,s=30): until(lambda:p.code() is not None,s,'SwiftOpen'); p.took=time.time()-p.t; return p.code()
def exp():   # what the made-up explorer was asked for (it is a moment later than SwiftOpen's end)
    f=os.path.join(STUB,'explorer.txt'); n=-1
    for _ in range(40):
        time.sleep(.15); l=[x for x in open(f,encoding='utf-8').read().split('\n') if x] if os.path.exists(f) else []
        if len(l)==n and _>6: break
        n=len(l)
    return l
def ours(minw=150):   # windows of the running SwiftHaul, whoever started it
    r=[]; exe=os.path.join(RUN,'SwiftHaul.exe').lower()
    def f(h,_):
        d=W.DWORD(); u.GetWindowThreadProcessId(h,C.byref(d)); p=k.OpenProcess(0x1000,False,d.value); b=C.create_unicode_buffer(600); n=W.DWORD(600); k.QueryFullProcessImageNameW(W.HANDLE(p),0,b,C.byref(n)); k.CloseHandle(W.HANDLE(p))
        if b.value.lower()==exe: r.append((h,d.value))
        return True
    u.EnumWindows(P(f),0); return r
k.OpenProcess.restype=W.HANDLE
def vis(): return [h for h,_ in ours() if u.IsWindowVisible(h) and rect(h)[2]>150]
def hosth(): return [h for h,_ in ours() if title(h)=='SwiftHaul host'][0]
def stop():
    l=ours()
    if not l: return
    pid=l[0][1]; u.PostMessageW(hosth(),0x8057,0,0); until(lambda:not ours(),15,'exit')
def ex(): time.sleep(1.1); return json.load(open(os.path.join(RUN,'data','ex.json'),encoding='utf-8'))
def tabs(): j=ex()['main']; return [t['st']['a' if t['st']['active']==0 else 'b'][0]['loc'] for t in j['tabs']]
def opened(p): return lambda:os.path.exists(os.path.join(RUN,'data','ex.json')) and p in tabs()
A_=os.path.join(DRV,'문서','2025'); B_=os.path.join(DRV,'사진','2026'); D_=os.path.join(DRV,'보관')
def pick(): return until(lambda:[h for h in vis() if title(h)=='SwiftHaul'],25,'question')[0]
def main():
    # ── turning on by the command line (made-up registry) ──
    fresh(); ok('status before',cli('folders status')==0); ok('on needs an answer',cli('folders on')==1); ok('nothing written',not os.path.exists(SO)); ok('on -y',cli('folders on -y')==0); ok('starter put out',os.path.exists(SO)); t=open(os.path.join(OD,'SwiftOpen.txt'),encoding='utf-8').read().split('\n'); ok('it knows where SwiftHaul is',t[0].lower()==os.path.join(RUN,'SwiftHaul.exe').lower(),t)
    # ── closed app: question, remembered ──
    p=so('"%s"'%A_); h=pick(); time.sleep(.6); pic(h,'o-ask'); wait(p); ok('closed app: started, question shown',p.code()==0 and p.took<15,p.took); key(h,0x31); until(opened(A_),20,'folder'); ok('SwiftExplorer shows the folder',True); ok('remembered',sets().get('open.with')=='explore'); ok('explorer not used',exp()==[])
    p=so('"%s\\"'%B_); wait(p); until(opened(B_),10,'second'); ok('running app: a new tab, no question',len([h for h in vis()])==1,p.took); ok('fast',p.took<1.5,p.took); print('warm',round(p.took*1000),'ms'); n=len(tabs()); wait(so('"%s"'%A_)); time.sleep(.5); ok('same folder again: no second tab',len(tabs())==n,tabs())
    f=os.path.join(D_,sorted(os.listdir(D_))[0]); f=os.path.join(f,sorted(os.listdir(f))[0]); fl=os.path.join(f,sorted(os.listdir(f))[3]); wait(so('"%s"'%fl)); until(opened(f),10,'file'); time.sleep(.6); j=ex()['main']; cur=j['tabs'][j['cur']]['st']; cur=cur['a' if cur['active']==0 else 'b'][0]; ok('a file: its folder, the file chosen',cur['loc']==f and title([x for x in kids(vis()[0])][0]) is not None,cur); pic(vis()[0],'o-file')
    w=vis()[0]; u.ShowWindow(w,6); time.sleep(.3); wait(so('--home')); time.sleep(.6); ok('Win+E brings the window back',not u.IsIconic(w)); a=App('"%s"'%B_,E_); until(lambda:a.code() is not None,15); ok('a folder dropped on the icon',a.code()==0)
    # ── places it can't show ──
    wait(so('"%s"'%os.path.join(DRV,'없는 폴더'))); ok('missing folder: explorer says so',len(exp())==1 and '없는 폴더' in exp()[0],exp()); wait(so('"::{26EE0668-A00A-44D7-9371-BEB064C98683}"')); ok('control panel stays in explorer',len(exp())==2 and '::{26EE' in exp()[1]); lock=os.path.join(DRV,'잠김'); os.makedirs(lock); me=os.environ['USERNAME']; subprocess.run(['icacls',lock,'/deny',me+':(RD)'],capture_output=True); wait(so('"%s"'%lock)); ok('no permission: explorer asks',len(exp())==3 and '잠김' in exp()[2],exp()); subprocess.run(['icacls',lock,'/remove:d',me],capture_output=True)
    stop()
    # ── SwiftCommand, two at once, cancel, once only ──
    put(**{'open.with':None}); p=so('"%s"'%A_); h=pick(); q=so('"%s"'%B_); wait(q); wait(p); time.sleep(.4); pic(h,'o-ask2'); ok('a second folder joins the question',len([x for x in vis() if title(x)=='SwiftHaul'])==1); key(h,0x1B); until(lambda:not ours(),10,'ends after cancel'); ok('cancel: nothing opened, app ends',True)
    p=so('"%s"'%A_); h=pick(); c=[x for x in kids(h) if '다음에도' in title(x)]; ok('box for next time',len(c)==1); click(c[0],10,10); key(h,0x32); until(lambda:[x for x in vis() if 'SwiftCommand' in title(x)],15,'command'); time.sleep(1); j=json.load(open(os.path.join(RUN,'data','fm.json'),encoding='utf-8')); ok('SwiftCommand shows it',A_ in (j['a'][j['ca']]['loc'],j['b'][j['cb']]['loc']),j['a']); ok('not remembered',not sets().get('open.with'),sets()); pic(vis()[0],'o-command'); stop()
    # ── broken SwiftHaul ──
    os.remove(os.path.join(STUB,'explorer.txt')); put(**{'open.with':'explore'}); cfg=os.path.join(OD,'SwiftOpen.txt'); was=open(cfg,encoding='utf-8').read(); rep=lambda x:open(cfg,'w',encoding='utf-8',newline='').write('\n'.join([x]+was.split('\n')[1:])); mode=lambda m:open(os.path.join(STUB,'mode.txt'),'w').write(m)
    fail=os.path.join(OD,'SwiftOpen.fail'); rep(os.path.join(RUN,'없음.exe')); wait(p:=so('"%s"'%A_)); ok('SwiftHaul missing: explorer at once',len(exp())==1 and p.took<1,p.took); rep(T_); mode('crash'); wait(p:=so('"%s"'%A_)); ok('SwiftHaul crashes: explorer at once',len(exp())==2 and p.took<3,p.took); mode('zero'); wait(p:=so('"%s"'%A_)); ok('ends without a word: explorer after 5 s',len(exp())==3 and 4<p.took<8,p.took); mode('hang'); wait(p:=so('"%s"'%A_)); wait(p:=so('"%s"'%A_)); ok('three failures in a row: no more waiting',p.took<1 and len(exp())==5,p.took); os.remove(fail); wait(p:=so('"%s"'%A_)); ok('hangs while starting: explorer after 20 s',len(exp())==6 and 19<p.took<24,p.took); rep(t[0]); os.remove(fail)
    for x in [x for x in subprocess.run(['powershell','-NoProfile','-Command',"(Get-CimInstance Win32_Process -Filter \"Name='CmdrTests.exe'\" | ? { $_.CommandLine -like '*--folder*SwiftOpen.*' }).ProcessId"],capture_output=True,text=True,creationflags=0x08000000).stdout.split()]: k.TerminateProcess(W.HANDLE(k.OpenProcess(1,False,int(x))),1)
    a=App('',dict(E_,SWIFT_TEST_DEAF='1')); a.win('Swift'); time.sleep(1.5); n=len(tabs()) if os.path.exists(os.path.join(RUN,'data','ex.json')) else 0; wait(p:=so('"%s"'%D_)); ok('running but not answering: explorer after 5 s',len(exp())==7 and 4<p.took<8,p.took); stop()
    os.environ.pop('SWIFT_TEST_DEAF',None); wait(so('"%s"'%A_)); until(opened(A_),15,'works again'); time.sleep(.5); ok('works again, failures forgotten',not os.path.exists(fail) and len(exp())==7)
    # ── the mode used last ──
    stop(); a=App('',E_); h=a.win('Swift'); time.sleep(1); ok('starts in the mode used last','SwiftExplorer' in title(h),title(h)); close(a); a=App('--search',E_); h=a.win('SwiftSearch'); ok('the command line wins',True); time.sleep(.6); close(a); a=App('',E_); h=a.win('Swift'); time.sleep(.6); ok('and counts as used',title(h).startswith('SwiftSearch'),title(h)); close(a)
    a=App('--explore --new',E_); time.sleep(2.5); w1=vis(); b=App('--command',E_); until(lambda:[x for x in vis() if 'SwiftCommand' in title(x)],15); time.sleep(.8); m=[x for x in vis() if 'SwiftCommand' in title(x)][0]; ok('two windows',len(vis())>=2,[title(x) for x in vis()]); ok('last used = SwiftCommand',sets()['mode.last']=='command'); u.PostMessageW(m,0x112,0xF060,0); time.sleep(1); e=vis()[0]; u.SendMessageW(e,6,1,None); time.sleep(.3); u.PostMessageW(e,0x112,0xF060,0); until(lambda:not ours(),12,'both closed'); ok('the window closed last decides',sets()['mode.last']=='explore',sets()['mode.last'])
    put(**{'mode.start':'mv'}); a=App('',E_); h=a.win('Swift'); ok('always this mode',title(h).startswith('SwiftMV'),title(h)); close(a); put(**{'mode.start':None})
    # ── taking over by the command line: start at sign-in goes on with it and off again (simulated) ──
    sim=lambda:open(ENV['NOWKIT_AUTOSTART_SIM'],encoding='utf-8').read() if os.path.exists(ENV['NOWKIT_AUTOSTART_SIM']) else ''; ok('takeover on',cli('folders on --takeover -y')==0 and sets().get('takeover')==True and '--autostart normal' in sim(),sim()); ok('all off',cli('folders off')==0 and not sets().get('takeover') and json.loads(sim())['log'].endswith('run -\n') and not os.path.exists(SO),sim()); cli('folders on -y'); ok('on again',os.path.exists(SO))
    # ── back ──
    ok('folders-back',cli('--folders-back')==0 and not os.path.exists(SO))
def cabinets():
    # made-up explorer windows of this process: real windows of class CabinetWClass, their places in a file
    fresh(**{'open.with':'explore','takeover':True,'mode.start':'explore'}); wn=C.WINFUNCTYPE(C.c_ssize_t,W.HWND,W.UINT,W.WPARAM,W.LPARAM); u.DefWindowProcW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM]; u.DefWindowProcW.restype=C.c_ssize_t; gone=[]; L={}
    def proc(h,m,w,l):
        if m==0x10: gone.append(h)
        return u.DefWindowProcW(h,m,w,l)
    cb=wn(proc)
    class WC(C.Structure): _fields_=[('s',W.UINT),('p',wn),('a',C.c_int),('b',C.c_int),('i',W.HINSTANCE),('ic',W.HANDLE),('cu',W.HANDLE),('bg',W.HANDLE),('mn',W.LPCWSTR),('cn',W.LPCWSTR)]
    wc=WC(); wc.p=cb; wc.cn='CabinetWClass'; assert u.RegisterClassW(C.byref(wc)); u.CreateWindowExW.restype=W.HWND; u.CreateWindowExW.argtypes=[W.DWORD,W.LPCWSTR,W.LPCWSTR,W.DWORD,C.c_int,C.c_int,C.c_int,C.c_int,W.HWND,W.HANDLE,W.HINSTANCE,C.c_void_p]
    def save(): open(SHELL+'.t','w',encoding='utf-8').write('\n'.join('%d|%d|%s|%s'%(h,n,p,s) for h,(n,p,s) in L.items())); os.replace(SHELL+'.t',SHELL)
    def new(p,s='',n=1): h=u.CreateWindowExW(0,'CabinetWClass','explorer',0xCF0000,40,40,500,300,None,None,None,None); L[h]=(n,p,s); save(); u.ShowWindow(h,4); return h
    def pump(s,f=None):
        m=W.MSG(); e=time.time()+s
        while time.time()<e:
            while u.PeekMessageW(C.byref(m),None,0,0,1): u.DispatchMessageW(C.byref(m))
            if f and f(): return True
            time.sleep(.01)
        return False
    log=lambda:open(SHELL+'.log',encoding='utf-8').read().split() if os.path.exists(SHELL+'.log') else []
    old=new(D_); pre=u.CreateWindowExW(0,'CabinetWClass','preloaded',0xCF0000,60,60,500,300,None,None,None,None); a=App('',dict(E_,SWIFT_TEST_SHELL=SHELL)); w=a.win('Swift'); pump(2.5); ok('a window open before is left alone',not gone)
    L[pre]=(1,B_,''); save(); u.ShowWindow(pre,4); ok('a window Windows made beforehand and now shows',pump(8,lambda:pre in gone),log()); h=new(A_); t=time.time(); ok('new window: taken over and closed',pump(8,lambda:h in gone),log()); print('takeover',round((time.time()-t)*1000),'ms'); ok('same folder in SwiftHaul',pump(5,opened(A_)))
    names=sorted(os.listdir(os.path.join(DRV,'사진','2026'))); sub=os.path.join(B_,names[0]); fs=sorted(os.listdir(sub))[:3]; h=new(sub,';'.join(fs)); ok('window with chosen files',pump(8,lambda:h in gone),log()); pump(1.2); pic(w,'o-takeover'); probe=[x for x in kids(w) if '3' in title(x) and '선택' in title(x)]; print('status:',[title(x) for x in kids(w) if title(x)][-6:])
    n=len(gone); keep=[new('::{645FF040-5081-101B-9F08-00AA002F954E}'),new(os.path.join(DRV,'없음')),new(D_,'',2),new('search-ms:x')]; pump(3); ok('recycle bin, unreadable, several tabs, search: left alone',len(gone)==n,log()[-4:]); u.PostMessageW(w,0x112,0xF060,0); pump(2); ok('closing the window keeps SwiftHaul waiting',a.code() is None); h=new(B_); ok('and it still takes over',pump(9,lambda:h in gone),log()[-3:]); ok('window is back',len(a.tops())>=1)
    for x in [x for x in L if x not in gone]: u.DestroyWindow(x)
    stop_=lambda:u.PostMessageW(host(a),0x8057,0,0); stop_(); pump(8,lambda:a.code() is not None); ok('ends cleanly',a.code()==0,a.code())
def card():
    # the settings: explanation first, then on; everything back with one button
    for lg,th in (('ko','dark'),('en','light')):
        KO=lg=='ko'; t=lambda a,b:a if KO else b; fresh(**{'mode.start':'mv','lang':lg,'theme':th}); a=App('',E_); w=a.win('Swift'); time.sleep(1.5)
        def cmd(c): f=os.path.join(RUN,'cmd.txt'); open(f,'w',encoding='utf-8').write(c); u.PostMessageW(host(a),0x8056,0,w); until(lambda:not os.path.exists(f),10,c); time.sleep(.5)
        def find(tx): return [c for c in kids(w) if title(c)==tx]
        def see(tx):
            for y in range(0,9000,300):
                cmd('scroll:%d'%y); c=find(tx)
                if c and rect(w)[1]+80<rect(c[0])[1]<rect(w)[1]+rect(w)[3]-420: return c[0]
            raise SystemExit('not found '+tx)
        cmd('page:settings'); c=see(t('다른 프로그램이 폴더를 열 때 SwiftHaul 로','Use SwiftHaul when another program opens a folder')); pic(w,'c-card-'+lg); click(c,12,12); d=until(lambda:[x for x in a.tops() if x!=w],8,'explanation')[0]; time.sleep(.5); pic(d,'c-why1-'+lg); ok('nothing written before the answer',not os.path.exists(SO)); b=[x for x in kids(d) if title(x)==t('취소','Cancel')][0]; click(b,15,12); time.sleep(.8); ok('cancel writes nothing',not os.path.exists(SO))
        c=see(t('다른 프로그램이 폴더를 열 때 SwiftHaul 로','Use SwiftHaul when another program opens a folder')); click(c,12,12); d=until(lambda:[x for x in a.tops() if x!=w],8,'explanation')[0]; time.sleep(.3); b=[x for x in kids(d) if title(x)==t('켜기','Turn on')]; ok('button',len(b)==1,[title(x) for x in kids(d)]); click(b[0],15,12); until(lambda:os.path.exists(SO),10,'on'); time.sleep(.8)
        c=see(t('탐색기가 그래도 여는 폴더 창 넘겨받기','Take over folder windows that File Explorer still opens')); click(c,12,12); d=until(lambda:[x for x in a.tops() if x!=w],8,'explanation 2')[0]; time.sleep(.5); pic(d,'c-why2-'+lg); b=[x for x in kids(d) if title(x)==t('켜기','Turn on')][0]; click(b,15,12); until(lambda:sets().get('takeover'),8,'takeover'); time.sleep(1); c=see(t('모두 앞의 설정으로 되돌리기','Put everything back to the earlier settings')); pic(w,'c-on-'+lg); click(c,20,12); until(lambda:not os.path.exists(SO),8,'all back'); time.sleep(.6); ok('one button: all back',not sets().get('takeover')); stop()
if __name__=='__main__':
    for x in sys.argv[1:] or ['main','cabinets','card']: globals()[x]()
    print('ok %d fail %d'%tuple(N))
