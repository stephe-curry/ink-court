"""Blender source, metres. Build segmented rig proxies and export local joint meshes."""
import bpy as b, math as m, json, pathlib, random
from mathutils import Vector
base=pathlib.Path(__file__).resolve().parents[1]
b.ops.wm.read_factory_settings(use_empty=True)
random.seed(18)
palette=['242128','464048','efe7d5','b4a999','ad261c','422e23','b38958','e0b597','15141b','928576','e5dbbf','817673']
def xyz(p):return (p[0],-p[2],p[1])
def color(k):return tuple((int(palette[k][i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
mats=[]
for i,c in enumerate(palette):
 mat=b.data.materials.new('Ink '+c);mat.diffuse_color=color(i);mats.append(mat)
def joint(name,parent,p):
 global j
 j=dict(name=name,parent=parent,p=list(p),v=[],tri=[],colors=[])
 data.append(j);pos[name]=Vector(p)+pos.get(parent,Vector())
def face(v,k):
 n=len(j['colors'])
 for a in v:j['v'].extend(a);j['colors'].append(k)
 for i in range(1,len(v)-1):j['tri'].extend([n,n+i,n+i+1])
def shell(rings,k,n=16,pleat=0):
 rows=[]
 for y,w,d,*more in rings:
  x,z,tilt=(more+[0,0,0])[:3];row=[]
  for i in range(n):
   t=m.tau*i/n;f=1+pleat*m.cos(8*t)
   row.append((x+w*f*m.sin(t),y+tilt*m.sin(t),z+d*f*m.cos(t)))
  rows.append(row)
 for l,(a,c) in enumerate(zip(rows,rows[1:])):
  for i in range(n):
   face([a[i-1],a[i],c[i],c[i-1]],k[l] if type(k)==list else k)
 for row in [rows[0][::-1],rows[-1]]:face(row,k if type(k)==int else k[0])
def oval(p,r,k,n=12):
 shell([(p[1]+r[1]*m.sin(a),r[0]*m.cos(a),r[2]*m.cos(a),p[0],p[2]) for a in [-1.55,-1,-.5,0,.5,1,1.55]],k,n)
def actor(name,t,offset):
 global data,pos
 pos={};data=[];hero=t==0; fast=t==2
 joint('Base','',(0,0,0))
 joint('Waist','Base',(0,.94,0))
 shell([(-.15,.17,.13),(.06,.148,.115),(.43,.246,.135),(.49,.082,.09)],0 if hero else 1)
 for s in [-1,1]:
  face([(s*.08,.49,.075),(s*.145,.455,.095),(-s*.105,.125,.128),(-s*.14,.15,.127)],2 if hero else 8)
 shell([(.06,.16,.13),(.13,.18,.135)],4 if hero else 8)
 if hero:oval((.12,.092,.103),(.038,.04,.035),4)
 joint('Head','Waist',(0,.49,0))
 oval((0,.15,0),(.121,.164,.12),8,20)
 oval((0,.12,.066),(.10,.127,.082),7 if hero else 10,20)
 for s in [-1,1]:
  oval((s*.041,.136,.142),(.024,.008,.009),8)
  face([(s*.055,.24,.136),(s*.11,.255,.08),(s*.105,-.03,.14)],8)
 if hero:
  shell([(.195,.427,.427),(.209,.432,.432),(.31,.13,.13),(.34,.08,.08)],[5,6,5],48)
  for i in range(40):
   t0=i*m.tau/40
   face([(r*m.sin(t0+a),y,r*m.cos(t0+a)) for r,y,a in [(.42,.214,0),(.42,.214,.017),(.085,.343,0)]],5)
  oval((0,.356,0),(.066,.078,.068),8)
 else:
  shell([(.22,.16,.15),(.255,.16,.15),(.26,.107,.105),(.44 if fast else .35,.086,.095)],8,6)
  face([(-.045,.252,.161),(.045,.252,.161),(.036,.165,.157),(-.036,.165,.157)],3)
  for s in [-1,1]:face([(s*.09,.12,.14),(s*.058,.115,.15),(s*.085,-.05,.14)],0)
 joint('Hair','Waist',(0,.73,-.106))
 for s in [-1,0,1]:
  shell([(0,.045,.03,s*.05),(-.22,.059,.032,s*.055,-.08),(-.49,.028,.023,s*.088,-.14),(-.63+.09*s,.003,.005,s*.12,-.21)],8,8)
 joint('Robe','Waist',(0,.065,0))
 shell([(0,.16,.125),(-.21,.207,.19,0,-.02),(-.52,.275,.266,0,-.061),(-.68,.326,.31,0,-.07,.045)], [1,1,3] if hero else [0,1,0],32,.056)
 for i in range(12):
  a=i*m.tau/12
  def point(h,t):
   r=.172+.26*h
   return (r*m.sin(t),-h,r*.94*m.cos(t)-.11*h)
  h=random.uniform(.46,.71)
  face([point(.02,a),point(.02,a+.52),point(h,a+.55),point(h+.055,a+.04)],0 if i%2 else 1)
  if hero:
   for f in range(6):
    u=a+.087*f;v=.32+.17*m.sin(u)+random.uniform(-.028,.028)
    face([point(v,u),point(v+.084,u+.033),point(v+.17,u+.19),point(v+.07,u+.11)],2)
 for s,l in [(-1,'L'),(1,'R')]:
  joint('Sash'+l,'Waist',(s*.12,.1,-.102))
  face([(0,0,0),(s*.05,0,0),(s*.24,-.31,-.28),(s*.19,-.34,-.27)],4 if hero else 8)
  face([(s*.24,-.31,-.28),(s*.19,-.34,-.27),(s*.23,-.61,-.62),(s*.26,-.56,-.61)],4 if hero else 8)
  joint('Leg'+l,'Waist',(s*.10,0,0))
  shell([(0,.082,.1),(-.275,.119,.13),(-.46,.085,.095)],3 if hero else 0)
  joint('Knee'+l,'Leg'+l,(0,-.45,0))
  shell([(0,.089,.091),(-.07,.108,.1),(-.14,.075,.08),(-.415,.058,.068)],[3 if hero else 1,1,0])
  oval((0,-.424,.061),(.081,.064,.15),8)
  joint('Arm'+l,'Waist',(s*.208,.392,0))
  shell([(.054,.084,.081),(-.06,.108,.106),(-.23,.131,.106),(-.345,.093,.085)], [0,2,2] if hero else [8,1,0],12,.06)
  joint('Elbow'+l,'Arm'+l,(0,-.318,0))
  shell([(0,.095,.091),(-.1,.11,.112),(-.155,.064,.066),(-.295,.046,.041)],[2 if hero else 1,3,0])
  for h in [.18,.22,.26]:shell([(-h,.068,.066),(-h-.012,.065,.065)],1)
  oval((0,-.33,0),(.051,.072,.051),7 if hero else 3)
 joint('Blade','ElbowR',(0,-.33,0))
 shell([(-.16,.022,.026),(.118,.024,.026),(.134,.091,.034),(.165,.084,.03)],[5,6,6],8)
 shell([(.159,.032,.013),(.99,.022,.01),(1.105,.001,.001)],2,4)
 posx=offset
 arm=b.data.armatures.new(name);rig=b.data.objects.new(name,arm);b.context.collection.objects.link(rig)
 rig.location.x=posx;b.context.view_layer.objects.active=rig;b.ops.object.mode_set(mode='EDIT')
 for q in data:
  bone=arm.edit_bones.new(q['name']);bone.head=xyz(pos[q['name']]);bone.tail=bone.head+Vector((0,0,.12))
  if q['parent']:bone.parent=arm.edit_bones[q['parent']]
 b.ops.object.mode_set(mode='OBJECT')
 for q in data:
  if not q['v']:continue
  mesh=b.data.meshes.new(q['name']);v=q['v'];tri=q['tri']
  mesh.from_pydata([xyz(Vector(v[i:i+3])+pos[q['name']]) for i in range(0,len(v),3)],[],[tri[i:i+3] for i in range(0,len(tri),3)])
  for mat in mats:mesh.materials.append(mat)
  for poly in mesh.polygons:poly.material_index=q['colors'][poly.vertices[0]]
  obj=b.data.objects.new(q['name'],mesh);b.context.collection.objects.link(obj);obj.parent=rig
  group=obj.vertex_groups.new(name=q['name']);group.add(list(range(len(mesh.vertices))),1,'REPLACE')
  obj.modifiers.new('Rig','ARMATURE').object=rig
 (base/'Game/Assets/Resources'/(name+'.json')).write_text(json.dumps(dict(parts=data,palette=palette),separators=(',',':')))
for i,n in enumerate(['D2','Servant','Courier']):actor(n,i,i*1.8)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(base/'Art/Court.blend'))
