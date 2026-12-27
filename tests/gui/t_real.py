# SwiftExplorer: 진짜와 같은 길로 가는 글쇠 (Ctrl · Alt · Shift 를 누른 채) · Ctrl/Shift 클릭 · 천천히 두 번 누르기 · OLE 끌어 놓기 (다른 프로그램으로 · 에서 · 창에서 창으로) · 여러 켜는 방법
#   보이지 않는 데스크톱에는 진짜 입력을 넣을 수 없음: 앱 스레드의 글쇠 상태를 눌린 것으로 두고 신호를 보냄. OLE 는 마우스 자리를 (0,0) 으로 보므로 놓을 창을 그 자리에 둠
#   python tests/gui/t_real.py   (먼저 tests/CmdrTests 를 bin\tests 에 빌드)
from gui import *
from t_pages import S
import t_explore as E
from t_explore import ex,wins,bar,grids,D,ok,until
T_=os.path.join(ROOT,'bin','tests','CmdrTests.exe'); u.SetWindowPos.argtypes=[W.HWND,C.c_void_p,C.c_int,C.c_int,C.c_int,C.c_int,W.UINT]
class GTI(C.Structure): _fields_=[('cb',W.DWORD),('fl',W.DWORD)]+[(n,W.HWND) for n in 'act foc cap menu move caret'.split()]+[('r',W.RECT)]
def gti(h): g_=GTI(); g_.cb=C.sizeof(GTI); u.GetGUIThreadInfo(u.GetWindowThreadProcessId(h,None),C.byref(g_)); return g_
def helper(args):
    p=Proc('"%s" %s'%(T_,args),RUN); ALL.append(p); return p,until(lambda:p.tops(150),10)[0]
def cmd(h,c): f=os.path.join(RUN,'cmd.txt'); open(f,'w',encoding='utf-8').write(c); u.PostMessageW(E.H(a),0x8056,0,h); until(lambda:not os.path.exists(f),10,c); time.sleep(.3)
def keys(h,s): cmd(h,'key:'+s); time.sleep(.35)
def tabs(): j=ex()['main']; return [t['st']['a' if t['st']['active']==0 else 'b'][0]['loc'] for t in j['tabs']],j['cur']
def ldrag(h,g,x,y,drop):   # hold the left button on a row, wander until the drag has begun, put the target at the pointer's place, let go
    cmd(h,'hold:LButton'); m=lambda c,msg,x,y,w:u.PostMessageW(c,msg,w,((y&0xffff)<<16)|(x&0xffff)); m(g,0x201,x,y,1); time.sleep(.1); [m(g,0x200,x+i*D(6),y+i*D(4),1) for i in range(4)]; c=until(lambda:(lambda q:q if q and q!=g and 'CLIPBRD' in cls(q) else None)(gti(h).cap),6,'drag begins'); drop(); time.sleep(.2)
    for i in range(6): m(c,0x200,5+i,5,1); time.sleep(.06)
    time.sleep(.3); open(os.path.join(RUN,'cmd.txt'),'w').write('hold:'); u.PostMessageW(E.H(a),0x8056,0,h); until(lambda:not os.path.exists(os.path.join(RUN,'cmd.txt')),5); m(c,0x202,5,5,0); time.sleep(1.2)
def at0(h,c): x,y,w,hh=rect(h); cx,cy,cw,ch=rect(c); u.SetWindowPos(h,C.c_void_p(-1),x-(cx+cw//2),y-(cy+ch-D(30)),0,0,0x11)   # its lower middle at (0,0)
if __name__=='__main__':
    setup({'mode.start':'explore','theme':'light','tray.told':True,'fm.dropask':False}); drive(False); doc=os.path.join(DRV,'문서','2025'); pic_=os.path.join(DRV,'사진'); a=App('--explore "%s"'%doc); E.a=a; h=until(lambda:wins(a),15)[0]; time.sleep(2.5); b=bar(h); g=grids(h)[-1]; click(g,D(400),rect(g)[3]-D(20))
    n0=len(tabs()[0]); keys(h,'Ctrl+T'); ok('Ctrl+T new tab',len(tabs()[0])==n0+1); keys(h,'Ctrl+W'); ok('Ctrl+W closes it',len(tabs()[0])==n0); keys(h,'Ctrl+Shift+T'); ok('Ctrl+Shift+T brings it back',len(tabs()[0])==n0+1); keys(h,'Ctrl+W'); c0=tabs()[1]; keys(h,'Ctrl+Tab'); ok('Ctrl+Tab next tab',tabs()[1]!=c0); keys(h,'Ctrl+Shift+Tab'); ok('Ctrl+Shift+Tab back',tabs()[1]==c0); keys(h,'Ctrl+D1'); ok('Ctrl+1 first tab',tabs()[1]==0); keys(h,'Ctrl+D9'); ok('Ctrl+9 last tab',tabs()[1]==n0-1)
    keys(h,'Alt+Up'); ok('Alt+Up goes up',tabs()[0][tabs()[1]]==os.path.dirname(doc),tabs()); keys(h,'Alt+Left'); ok('Alt+Left goes back',tabs()[0][tabs()[1]]==doc); keys(h,'Alt+Right'); ok('Alt+Right goes forward',tabs()[0][tabs()[1]]==os.path.dirname(doc)); keys(h,'Back'); ok('Backspace goes back',tabs()[0][tabs()[1]]==doc)
    n=len(edits(h)); keys(h,'Alt+D'); ok('Alt+D opens the address',len(edits(h))==n+1); keys(h,'Escape'); keys(h,'Ctrl+L'); ok('Ctrl+L too',len(edits(h))==n+1); keys(h,'Escape'); g=grids(h)[-1]
    keys(h,'Home'); keys(h,'F2'); e=[x for x in edits(h) if u.GetParent(x)==g]; ok('F2 opens the name',len(e)==1 and title(e[0])==sorted(os.listdir(doc))[0],[title(x) for x in e]); keys(h,'Escape'); ok('Escape leaves it',not [x for x in edits(h) if u.GetParent(x)==g])
    v=lambda:(lambda j:(lambda s:s['a' if s['active']==0 else 'b'][0])(j['tabs'][j['cur']]['st']))(ex()['main']); keys(h,'Ctrl+Shift+D5'); ok('Ctrl+Shift+5 list view',v()['view']=='Brief',v()['view']); pic(h,'x-list'); keys(h,'Ctrl+Shift+D6'); ok('Ctrl+Shift+6 details',v()['view']=='Details')
    keys(h,'Ctrl+Oem5'); j=ex()['main']; ok('Ctrl+\\ splits',j['tabs'][j['cur']]['st']['dual']); keys(h,'Ctrl+Oem5'); keys(h,'Ctrl+Shift+N'); ok('Ctrl+Shift+N new folder',any(x.startswith('새 폴더') for x in os.listdir(doc)),os.listdir(doc)[:4]); e=[x for x in edits(h) if u.GetParent(x)==grids(h)[-1]]; ok('its name is open for typing',len(e)==1 and title(e[0])=='새 폴더',[title(x) for x in e]); keys(h,'Escape'); os.rmdir(os.path.join(doc,'새 폴더')); time.sleep(.8); w0=len(wins(a)); keys(h,'Ctrl+N'); ok('Ctrl+N new window',len(wins(a))==w0+1); h2=[x for x in wins(a) if x!=h][0]
    # 마우스: Ctrl · Shift 를 누른 채, 탭도 · 천천히 두 번 누르기
    u.SetForegroundWindow(h); g=grids(h)[-1]; rw=lambda i:D(26)+int(D(1)*0)+i*ROW+ROW//2
    import ctypes; ROW=None
    cmd(h,'go:'+doc); names=sorted(os.listdir(doc))
    def sel(): return title(g)
    pic(h,'x-real'); # row height: measured from the renamed box of the first row
    keys(h,'Home'); keys(h,'F2'); e=[x for x in edits(h) if u.GetParent(x)==g][0]; y0=rect(e)[1]+rect(e)[3]//2-rect(g)[1]; keys(h,'Escape'); keys(h,'Down'); keys(h,'F2'); e=[x for x in edits(h) if u.GetParent(x)==g][0]; ROW=rect(e)[1]+rect(e)[3]//2-rect(g)[1]-y0; second=title(e); keys(h,'Escape'); ok('rows measured',ROW>10,ROW)
    x1=D(60); click(g,x1,y0); time.sleep(.2); click(g,x1,y0); e=[]; t0=time.time()
    while time.time()-t0<2 and not e: e=[x for x in edits(h) if u.GetParent(x)==g]; time.sleep(.05)
    ok('slow second click opens the name',len(e)==1,time.time()-t0); keys(h,'Escape'); time.sleep(.3); click(g,x1,y0+ROW); time.sleep(.9); ok('first click only chooses',not [x for x in edits(h) if u.GetParent(x)==g])
    b=bar(h); click(b,D(60),D(20)); cmd(h,'hold:Ctrl'); tw=min(D(230),(rect(b)[2]-D(64))//max(1,len(tabs()[0]))); click(b,tw+tw//2,D(20)); cmd(h,'hold:'); n=len(tabs()[0]); cmd(h,'tab.close'); ok('Ctrl+click chooses several tabs, closed together',len(tabs()[0])==max(1,n-2),(n,tabs()))
    # OLE: 다른 프로그램으로
    cmd(h,'go:'+os.path.join(doc,names[0])); time.sleep(.6); src=sorted(os.listdir(os.path.join(doc,names[0]))); out=os.path.join(RUN,'got.txt'); tp,th=helper('--ole-target "%s"'%out); u.SetWindowPos(th,None,900,500,320,240,0x10); u.SetWindowPos(h,None,300,200,0,0,0x11); g=grids(h)[-1]; click(g,D(60),y0); ldrag(h,g,D(60),y0,lambda:u.SetWindowPos(th,C.c_void_p(-1),-100,-100,320,240,0x10)); r=open(out,encoding='utf-8').read() if os.path.exists(out) else ''; ok('dragged out: another program receives the file',os.path.dirname(r.split('\n')[0])==os.path.join(doc,names[0]) and 'Copy' in r,r[-60:]); tp.kill()
    # 다른 프로그램에서
    ext=os.path.join(RUN,'밖'); os.makedirs(ext); f=os.path.join(ext,'made up.txt'); open(f,'w').write('hello'); u.SetWindowPos(th,None,900,500,320,240,0x10); sp,sh=helper('--ole-source copy "%s"'%f); u.SetWindowPos(sh,None,900,500,320,240,0x10); here=os.path.join(doc,names[0]); at0(h,grids(h)[-1]); time.sleep(.3); u.PostMessageW(sh,0x201,1,(60<<16)|60)
    for _ in range(60):
        time.sleep(.08); c=gti(sh).cap
        if c: u.PostMessageW(c,0x200,1,(5<<16)|5)
        if title(sh).startswith('done'): break
    until(lambda:os.path.exists(os.path.join(here,'made up.txt')) or time.sleep(.1),8,None); ok('dropped in from another program: file arrives, original per drive rule',os.path.exists(os.path.join(here,'made up.txt')) and open(os.path.join(here,'made up.txt')).read()=='hello',(title(sh),os.path.exists(f))); sp.kill()
    # 창에서 창으로
    u.SetWindowPos(h,C.c_void_p(-2),300,200,0,0,0x11); time.sleep(.3); cmd(h2,'go:'+pic_); time.sleep(.5); g=grids(h)[-1]; click(g,D(60),y0+ROW); lst=set(os.listdir(here)); ldrag(h,g,D(60),y0+ROW,lambda:at0(h2,grids(h2)[-1])); until(lambda:len(os.listdir(here))<len(lst) or time.sleep(.1),8,None); gone=lst-set(os.listdir(here)); ok('window to window on one drive moves',len(gone)==1 and os.path.exists(os.path.join(pic_,list(gone)[0])),gone)
    # 여러 켜는 방법: 작업 표시줄 목록의 '새 창' · 드라이브 이름 끝의 역빗금 · 단축키 신호
    w0=len(wins(a)); c=App('--explore --new'); until(lambda:c.code() is not None,10,'second start ends'); time.sleep(.8); ok('taskbar "new window"',len(wins(a))==w0+1,(w0,len(wins(a)))); c=App('--explore "%s\\"'%pic_); until(lambda:c.code() is not None,10); time.sleep(1); j=ex(); ok('folder with a backslash at the end opens',any(t['st'][k_][0]['loc'].rstrip('\\')==pic_ for w in [j['main']]+j['torn'] for t in w['tabs'] for k_ in 'ab')); c=App('--folders-back'); until(lambda:c.code() is not None,10); ok('folders-back ends quietly',c.code()==0 and not c.tops(1),c.code())
    for w in wins(a): u.ShowWindow(w,6)
    time.sleep(.3); ok('all minimised',all(u.IsIconic(w) for w in wins(a))); u.PostMessageW(E.H(a),0x312,0x51F2,0); time.sleep(.8); ok('shortcut brings the last window up',sum(1 for w in wins(a) if not u.IsIconic(w))==1)
    u.PostMessageW(E.H(a),0x8057,0,0); until(lambda:a.code() is not None,15,'exit'); ok('ends cleanly',a.code()==0,a.code())
