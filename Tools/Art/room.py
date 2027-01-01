# Room, centered around tournament table. Local depth is positive inward.
block('Parquet',(0,0,-.86),(8.6,10.6,.07))
for side in [0,1]:
 for s in [-1,1]:
    xwall=side==0
    sep=4.15 if xwall else 5.10
    span=5 if xwall else 4
    def wp(u,v,z):return (s*(sep-v),u,z) if xwall else (u,s*(sep-v),z)
    def tile(m,u,v,z,a,b,c,w=0,k=1):
        block(m,wp(u,v,z),(b,a,c) if xwall else (a,b,c),w,k)
    def pole(m,u,v,z,t,r,n=10):lathe(m,*wp(u,v,0)[:2],[(z,r),(t,r)],n)
    tile('Shadow',0,-.08,1.24,span*2+.4,.11,4.24)
    tile('Oak',0,.066,-.224,span*2+.12,.12,1.21)
    tile('Oak',0,.116,.333,span*2+.12,.136,.068,.009)
    tile('Strip',0,.147,.288,span*2+.12,.015,.008)
    tile('Brass',0,.187,.347,span*2+.12,.009,.006)
    tile('Oak',0,.053,2.34,span*2+.12,.127,.104,.009)
    tile('Panel',0,.004,2.919,span*2+.3,.084,1.1)
    tile('Oak',0,.046,-.741,span*2+.16,.281,.168,.01)
    for i in range(-span,span+1):
        if i%2==span%2:
            tile('Oak',i,.058,1.36,.40,.09,2,.017)
            for j in range(-4,5):tile('Iron',i+j*.041,.113,1.36,.021,.039,2,.003)
            for h in [-1,1]:tile('Brass',i+.189*h,.095,1.36,.006,.012,2)
            if (xwall and abs(i) in (1,3)) or (not xwall and abs(i)==2):picture(i,wp,tile,(abs(i)+(2 if s>0 else 0)+(3 if i>0 else 0)+(0 if xwall else 1))%6)
            if not xwall and i==0 and s>0:scoreboard(wp,tile)
            continue
        tile('Panel',i,.008,1.36,1.65,.071,2,.013)
        for h in [-1,1]:
            tile('Oak',i+h*.714,.053,1.36,.036,.035,1.88,.006)
            tile('Brass',i+h*.682,.058,1.36,.005,.012,1.78)
            tile('Oak',i,.055,1.36+h*.929,1.443,.035,.035,.005)
            tile('Brass',i,.058,1.36+h*.891,1.368,.012,.005)
        # Fine stepped frame detailing in the four wide central panels.
        if (xwall and abs(i)==2) or (not xwall and abs(i)==1):
            for h in (-1,1):
                for l in range(3):
                    x0=i+h*(.58-l*.044)
                    tile('Brass',x0,.055,1.36,.006,.016,1.54-.15*l)
                    tile('Brass',x0-h*.108,.056,.593+.075*l,.218,.018,.006)
                    tile('Brass',x0-h*.108,.056,2.127-.075*l,.218,.018,.006)
                for v in (1,-1):
                    rod('Brass',wp(i+h*.376,.065,1.36+v*.767),wp(i+h*.275,.065,1.36+v*.665),.004,5)
        sconce(i,wp,tile,pole)
        if xwall and i==0:
            # Two matching cue racks either side of the wall sconce.
            for h in (-1,1):
                tile('Oak',h*.437,.123,.257,.343,.194,1.8,.027)
                for z in (-.573,.726):
                    tile('Iron',h*.437,.24,z,.341,.12,.062,.019)
                    tile('Brass',h*.437,.308,z,.337,.017,.014,.004)
                for j in range(4):
                    q=h*(.321+j*.077)
                    pole('Iron',q,.257,-.542,-.034,.018)
                    pole('Brass',q,.257,-.041,-.022,.018)
                    rod('Leather',wp(q,.257,-.022),wp(q,.257,.926),.014,10,.005)
                    pole('Brass',q,.257,.926,.94,.005)
                    pole('Shadow',q,.257,.94,.946,.005)
            continue
        # Folded seat backs, bottom cushions, brass side table.
        short=xwall and abs(i)==4
        mid=(3.52 if i>0 else -3.52) if short else i
        n=7 if short else 13
        width=n*.143
        q=PARTS['BackFrame'];tile('Oak',mid,q['center'][1],q['center'][2],width+.02,q['size'][1],q['size'][2],.012,3)
        chesterfield(mid,width,wp,tile)
        if not short:
            pole('Iron',i,1.292,-.824,-.778,.17,24)
            pole('Brass',i,1.292,-.78,-.268,.026,16)
            pole('Brass',i,1.292,-.278,-.25,.274,32)
            lathe('Oak',*wp(i,1.292,0)[:2],[(-.252,.262),(-.246,.276),(-.238,.280),(-.232,.277),(-.2305,.270)],48)
            mushroom(i,wp,pole)
