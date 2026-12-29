"""Cold Ember kit. Run through build_art.py -- --phase3 to keep the earlier kits intact."""
import math
import random


def build(start,box,loft,orb,rod,diamond,export):
    # Timber frame, hand-laid shingles and a lit window under each eave.
    start('Lodge')
    box((0,0,1.25),(4,3,2.5),'Sand',bevel=.09)
    box((0,0,.24),(4.22,3.18,.48),'Rock',bevel=.13)
    box((0,-1.55,1.01),(1.04,.12,2.02),'Bark')
    for x in range(-2,3):
        box((x*.193,-1.64,.94),(.17,.086,1.83),'Wood')
    for h in [.22,1.6]:
        box((0,-1.7,h),(1.02,.09,.085),'Gold')
    box((0,0,2.4),(4.25,3.25,.22),'Bark')
    for s in [-1,1]:
        for x in [.58,1.94]:
            box((s*x,-1.51,1.36),(.175,.22,2.12),'Bark')
        box((s*1.25,-1.52,1.45),(.94,.12,.96),'Bark')
        for i in [-1,1]:
            for j in [-1,1]:
                box((s*1.25+i*.19,-1.61,1.45+j*.19),(.31,.05,.31),'Sun')
        for j in range(5):
            for i in range(7):
                box((s*(.24+j*.46),.522*(i-3),3.88-j*.342),(.68,.511,.17),
                    ['Wine','Red','Autumn'][(i+2*j)%3],(0,s*.7,0),.04)
        rod((0,-1.835,4.14),(s*2.49,-1.835,2.34),.115,'Bark')
    rod((0,-1.94,4.1),(0,1.94,4.1),.155,'Bark')
    box((1.22,.72,3.76),(.62,.64,1.64),'Rock',bevel=.06)
    box((1.22,.72,4.56),(.78,.78,.23),'Ledge',bevel=.07)
    export().location.x=-6

    start('ColdForge')
    loft((0,0,0),[(0,1.42,1.29),(.48,1.32,1.25),(1.8,1.17,1.09),
                  (2.43,.61,.55),(3.4,.56,.54)],'Rock',10)
    for z,r in [(.16,1.46),(1.74,1.24),(2.44,.69),(3.35,.656)]:
        loft((0,0,z),[(0,r,r),(.18,r,r)],'Iron',10)
    for i in range(7):
        a=(i-3)*.415
        box((.81*math.sin(a),-1.06,.79+.81*math.cos(a)),(.37,.58,.34),
            'Stone' if i!=3 else 'Ledge',(0,a,0),.061)
    box((0,-1.216,.74),(1.31,.154,1.1),'Ink',bevel=.11)
    box((0,-1.31,.22),(2.21,.64,.34),'Slate',bevel=.083)
    for i in range(5):
        orb(((i-2)*.226,-1.41,.413),(.163,.137,.12),'Bark')
    diamond((0,-.85,2.12),.17,.292,'Ink')
    box((-1.27,-1.06,.38),(.62,.63,.75),'Wood',bevel=.09)
    box((-1.3,-1.07,.87),(1,.54,.23),'Iron',bevel=.06)
    rod((-1.62,-1.07,.9),(-2.19,-1.07,1.01),.21,'Slate',6,.02)
    export().location.x=5

    for smith in [False,True]:
        start('Smith' if smith else 'Envoy')
        coat='Leather' if smith else 'Pine'
        trim='Amber' if smith else 'Jade'
        for s in [-1,1]:
            box((s*.164,-.06,.16),(.246,.39,.316),'Bark',bevel=.06)
            rod((s*.3,0,1.12),(s*.41,-.22,.812),.132,coat)
            orb((s*.41,-.25,.81),(.113,.129,.133),'Sand',0)
        loft((0,0,0),[(.24,.43,.34),(.73,.313,.27),(1.09,.4,.295),(1.29,.208,.208)],coat,10)
        for h,r in [(.29,.437),(.731,.344),(1.16,.38)]:
            loft((0,0,h),[(0,r,r*.84),(.076,r,r*.84)],trim,10)
        diamond((0,-.31,1.09),.111,.134,'Gold')
        orb((0,0,1.54),(.347,.342,.37),'Sand',0,9)
        for s in [-1,1]:
            box((.107*s,-.332,1.562),(.061,.034,.072),'Ink',bevel=.008)
        if smith:
            loft((0,-.13,1.116),[(0,.08,.1),(.31,.35,.236),(.373,.315,.215)],'Bark',8)
            orb((0,0,1.755),(.36,.362,.182),'Bark',.02)
            rod((.416,-.256,.61),(.416,-.256,1.35),.042,'Wood')
            box((.416,-.256,1.332),(.207,.419,.201),'Iron',bevel=.04)
        else:
            loft((0,0,1.61),[(0,.466,.47),(.13,.361,.356),(.49,.062,.052,.127,.08)],'Pine',9)
            diamond((0,-.4,1.775),.082,.127,'Sun')
            box((0,-.36,.87),(.773,.124,.353),'Ivory',(.15,0,0),.03)
            diamond((0,-.445,.879),.077,.093,'Red')
        export().location=(2 if smith else -2,-4,0)

    start('RuneGate')
    for s in [-1,1]:
        for z,w,h,color in [(.28,.96,.56,'Rock'),(1.4,.66,1.76,'Iron'),(2.3,.94,.153,'Gold'),
                            (2.5,.85,.26,'Stone')]:
            box((s*1.61,0,z),(w,w,h),color,bevel=.08)
        diamond((s*1.61,-.365,1.43),.136,.432,'Rune')
    for i in range(11):
        a=(i-5)*.293
        box((1.61*math.sin(a),0,2.54+1.61*math.cos(a)),(.516,.77,.635),
            'Gold' if i==5 else 'Slate' if i%2 else 'Rock',(0,a,0),.06)
    diamond((0,-.412,4.1),.181,.343,'Rune')
    for i in range(12):
        a=i*math.pi/6
        box((math.sin(a),math.cos(a),.045),(.379,.086,.061),'Rune',(0,0,-a))
    export().location.y=5

    start('TowerShield')
    box((0,-.105,0),(.779,.186,1.21),'Gold',bevel=.061)
    box((0,-.148,0),(.641,.147,1.095),'Iron',bevel=.06)
    diamond((0,-.233,0),.25,.426,'Vermilion')
    diamond((0,-.318,0),.143,.247,'Sun')
    export().location=(0,-4,1)
    start('SunAxe')
    rod((0,0,-.39),(0,0,1.41),.051,'Bark')
    for h in [-.38,.26,.72,1.34]:
        rod((0,0,h),(0,0,h+.09),.078,'Gold')
    for s in [-1,1]:
        for i in range(5):
            a=(i-2)*.396
            rod((0,0,1.04),(0,s*.54*math.cos(a),1.04+.54*math.sin(a)),.085,'Iron',6,.142)
            rod((0,s*.5*math.cos(a),1.04+.5*math.sin(a)),(0,s*.71*math.cos(a),1.04+.71*math.sin(a)),.154,'Fire',6,.065)
    orb((0,0,1.05),(.166,.215,.212),'Gold',0)
    export().location=(1,-4,1)

    start('Vault')
    rng=random.Random(300)
    box((0,0,-1.03),(21,37,1.93),'Ink',bevel=.33)
    for i in range(-5,5):
        for j in range(-9,9):
            x,y=i*2+1,j*2+1
            box((x,y,-.065),(1.975,1.975,.13),rng.choice(['Rock','Rock','Iron','Rock']),bevel=.066)
    for s in [-1,1]:
        for i in range(-20,21,2):
            for x,y in [(12.4*s,i),(i,20.5*s)]:
                h=rng.uniform(1.56,4.62)
                loft((x,y,-1.24),[(0,2.26,2.11),(.68*h,1.65,1.42),(h,.86,.92)],
                     rng.choice(['Ink','Iron','Rock']),6,twist=.13,rough=.17)
        for j in range(-8,8):
            for x,color in [(2.91,'Slate'),(3.06,'Ink'),(8.48,'Fire')]:
                box((s*x,j*2+1,.01),(.081,1.971,.02),color)
    for radius,col in [(4.6,'Slate'),(4.32,'Ink'),(2.65,'Lake'),(1,'Slate')]:
        for i in range(36):
            a=i*math.pi/18
            box((math.sin(a)*radius,-11+math.cos(a)*radius,.021),
                (radius*.166,.126,.039),col,(0,0,-a))
    export().location.x=20
