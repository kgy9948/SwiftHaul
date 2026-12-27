# SwiftExplorer: 탭 · 여러 탭 · 나누기 · 떼기 · 붙이기 · 다시 켜면 그대로 · 이름 바꾸기와 되돌리기 · 찾기, 진짜 마우스 · 글쇠 신호로
#   python tests/gui/t_explore.py
from gui import *
from t_pages import S
D=lambda v:round(v*S)
def ex(): time.sleep(1.1); return json.load(open(os.path.join(RUN,'data','ex.json'),encoding='utf-8-sig'))
def run(h,cid):
    f=os.path.join(RUN,'cmd.txt'); open(f,'w',encoding='utf-8').write(cid); u.PostMessageW(H(a),0x8056,0,h); until(lambda:not os.path.exists(f),10,cid); time.sleep(.35)
def H(a): return host(a)
def wins(a): return [x for x in a.tops(300) if 'SwiftExplorer' in title(x)]
def bar(h): return min([c for c in kids(h) if abs(rect(c)[1]-rect(h)[1])<D(12) and rect(c)[3]<D(60) and rect(c)[2]>D(200)],key=lambda c:-rect(c)[0])
def grids(h): return sorted([c for c in kids(h) if rect(c)[3]>D(180) and rect(c)[2]>D(180) and rect(c)[0]-rect(h)[0]>D(200) and any(1 for k_ in [0])],key=lambda c:rect(c)[0])
def drag(c,x0,y0,pts):
    m=lambda msg,x,y,w:u.PostMessageW(c,msg,w,((y&0xffff)<<16)|(x&0xffff)); m(0x200,x0,y0,0); m(0x201,x0,y0,1); time.sleep(.1)
    for x,y in pts: m(0x200,x,y,1); time.sleep(.06)
    return lambda:(m(0x202,pts[-1][0],pts[-1][1],0),time.sleep(.6))
if __name__=='__main__':
    setup({'mode.start':'explore','theme':'light','tray.told':True}); drive(False); doc=os.path.join(DRV,'문서','2025'); a=App('--explore "%s"'%doc); h=until(lambda:wins(a),15)[0]; time.sleep(2.5); j=ex()['main']; ok('opens the folder given on the command line in a new tab',len(j['tabs'])==2 and j['cur']==1 and j['tabs'][1]['st']['a'][0]['loc']==doc,j['cur'])
    b=bar(h); names=lambda w=None:[t['st']['a' if t['st']['active']==0 else 'b'][0]['loc'] for t in (w or ex()['main'])['tabs']]
    run(h,'tab.new'); run(h,'go:'+os.path.join(DRV,'사진')); run(h,'tab.dup'); n=names(); ok('new tab, go, duplicate',len(n)==4 and n[2]==n[3]==os.path.join(DRV,'사진'),n)
    w=rect(b)[2]; tw=min(D(230),(w-D(64))//4); click(b,tw//2,D(20)); ok('click chooses a tab',ex()['main']['cur']==0); click(b,tw*3+tw//2,D(20)); u.PostMessageW(b,0x207,0x10,(D(20)<<16)|(tw*3+tw//2)); time.sleep(.4); ok('middle click closes',len(names())==3); run(h,'tab.reopen'); ok('reopened in its place',len(names())==4 and ex()['main']['cur']==3)
    # 끌어서 자리 바꾸기
    drag(b,tw//2,D(20),[(tw,D(20)),(tw*2,D(20)),(tw*2+tw*3//4,D(20))])(); n=names(); ok('dragging moves a tab',n.index('pc:')==2,n)
    run(h,'tab.lock'); ok('pinned tab goes to the front',[t['pin'] for t in ex()['main']['tabs']].index(True)==0); run(h,'tab.lock')
    # 나누기: 명령 · 저마다의 길
    run(h,'ex.split'); time.sleep(.5); pic(h,'x-split'); j=ex()['main']; c=j['tabs'][j['cur']]['st']; ok('split into two views',c['dual'] and len(c['a'])==1 and len(c['b'])==1); run(h,'go:'+doc); c=ex()['main']; c=c['tabs'][c['cur']]['st']; ok('each view has its own folder',c['a'][0]['loc']!=c['b'][0]['loc'],(c['a'][0]['loc'],c['b'][0]['loc'])); run(h,'ex.splitdown'); time.sleep(.4); pic(h,'x-splitdown'); run(h,'ex.splitdown'); ok('one view again',not (lambda q:q['tabs'][q['cur']]['st']['dual'])(ex()['main']))
    # 떼기: 탭 줄 밖으로 끌어 놓으면 새 창, 되돌려 끌면 다시 탭
    n0=len(names()); click(b,tw//2,D(20)); x0,y0,_,_=rect(b); r=rect(h); up=drag(b,tw//2,D(20),[(tw//2,D(60)),(tw//2,D(120)),(r[2]+D(40),r[3]//2)]); time.sleep(.3); g=[x for x in a.tops(100) if title(x)=='' and 'UAC' not in cls(x)]; ok('a label follows while dragging',len(g)>=1,len(g)); up(); time.sleep(1); ws=wins(a); ok('dropped outside: a window of its own',len(ws)==2 and len(names())==n0-1,(len(ws),len(names()))); h2=[x for x in ws if x!=h][0]; pic(h2,'x-torn'); j=ex(); ok('kept as a second window',len(j['torn'])==1 and len(j['torn'][0]['tabs'])==1)
    b2=bar(h2); bx,by,_,_=rect(b2); up=drag(b2,D(60),D(20),[(D(60),D(60)),(x0+tw-bx,y0+D(18)-by),(x0+tw*2+D(10)-bx,y0+D(18)-by)]); up(); time.sleep(1); ok('dragged back: a tab again, the empty window closes',len(wins(a))==1 and len(names())==n0,(len(wins(a)),len(names()))); 
    # 가장자리에 놓기 = 나란히
    h=wins(a)[0]; b=bar(h); click(b,tw//2,D(20)); n=len(names()); drag(b,tw//2,D(20),[(tw//2,D(70)),(rect(h)[2]-(rect(b)[0]-rect(h)[0])-D(40),rect(h)[3]//2)])(); j=ex()['main']; c=j['tabs'][j['cur']]['st']; ok('dropped at the right edge: side by side',c['dual'] and not c['stacked'] and len(j['tabs'])==n-1,(c['dual'],len(j['tabs']),n)); pic(h,'x-edge'); run(h,'ex.split')
    # 이름 바꾸기 · 되돌리기 · 찾기
    run(h,'go:'+doc); time.sleep(.5); run(h,'sel:사진 4'); run(h,'file.rename'); e=[x for x in edits(h) if title(x)=='사진 4']; ok('F2 opens the name',len(e)==1); settext(e[0],'새 이름'); key(e[0],0x0D); time.sleep(.8); ok('renamed on disk',os.path.isdir(os.path.join(doc,'새 이름')) and not os.path.exists(os.path.join(doc,'사진 4'))); run(h,'edit.undo'); time.sleep(.8); ok('undo gives the old name back',os.path.isdir(os.path.join(doc,'사진 4')))
    f=[x for x in edits(h)][-1]; settext(f,'회의록'); time.sleep(1.5); j=ex()['main']; l=j['tabs'][j['cur']]['st']; l=l['a' if l['active']==0 else 'b'][0]['loc']; ok('search field finds in the folder',l=='find:'+doc+'|회의록',l); pic(h,'x-find'); settext(f,''); time.sleep(.8); ok('emptied: the folder again',names()[j['cur']]==doc)
    # 여러 탭 함께 닫기
    for i in range(3): run(h,'tab.new')
    n=len(names()); run(h,'pick:%d,%d,%d'%(n-3,n-2,n-1)); run(h,'tab.close'); ok('three tabs closed at once',len(names())==n-3); run(h,'ex.newwin'); time.sleep(.6); ok('new window',len(wins(a))==2)
    # 글쇠 · 모드를 오가도 탭 그대로 · 테마를 바꿔도 창들 그대로
    g=grids(h)[-1]; n=len(edits(h)); key(g,0x73); ok('F4 opens the address for typing',len(edits(h))==n+1); key(edits(h)[0] if title(edits(h)[0]) else edits(h)[-1],0x1B); before=names(); mb=min([c for c in kids(h) if abs(rect(c)[1]-rect(h)[1])<D(12) and rect(c)[3]<D(60)],key=lambda c:rect(c)[0]); click(mb,D(20),D(18)); time.sleep(1); ok('to SwiftSearch',title(h).startswith('SwiftSearch'),title(h)); mb=min([c for c in kids(h) if abs(rect(c)[1]-rect(h)[1])<D(12) and rect(c)[3]<D(60)],key=lambda c:rect(c)[0]); wd=rect(mb)[2]; [click(mb,x,D(18)) for x in (D(400),) ]; time.sleep(1.2); ok('and back: the tabs are still there',len(wins(a))==2 and names()==before,(title(h),names()==before)); u.PostMessageW(H(a),0x8052,0,0); time.sleep(2.5); ok('theme changed: both windows again, tabs kept',len(wins(a))==2 and names()==before and len(ex()['torn'])==1,(len(wins(a)),)); [pic(x,'x-theme%d'%i) for i,x in enumerate(wins(a))]; h=[x for x in wins(a)][0]
    before=names(); j0=ex(); [u.PostMessageW(H(a),0x8057,0,0)]; until(lambda:a.code() is not None,15,'exit'); ok('ends cleanly',a.code()==0,a.code())
    a=App('--explore'); until(lambda:len(wins(a))==2,20,'both windows'); time.sleep(1.5); ok('all tabs and windows are back',names()==before and len(ex()['torn'])==1,(names(),before)); a.kill()
    s=open(os.path.join(RUN,'data','log.txt'),encoding='utf-8-sig').read() if os.path.exists(os.path.join(RUN,'data','log.txt')) else ''; ok('log is clean','오류' not in s and 'Exception' not in s,s[-700:]); print('ok %d fail %d'%tuple(N))
