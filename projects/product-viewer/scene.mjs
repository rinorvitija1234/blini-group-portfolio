// Procedural product visualization. All geometry is modeled in metres, Y up.
export function buildScene(T) {
  const scene = new T.Scene();
  scene.background = new T.Color('#d0b69a');
  const product = new T.Group(); product.position.y=-.025; scene.add(product);
  const ceramic = new T.MeshPhysicalMaterial({color:0xf8f8f2, roughness:.17, metalness:0, clearcoat:.6, clearcoatRoughness:.15});
  const seatMat = new T.MeshPhysicalMaterial({color:0xffffff, roughness:.22, clearcoat:.7});
  const chrome = new T.MeshStandardMaterial({color:0xd5d5d4, roughness:.19, metalness:1});
  const glass = new T.MeshPhysicalMaterial({color:0x272724, roughness:.08, metalness:.35, clearcoat:1});
  const cyan = new T.MeshStandardMaterial({color:0x68f8ff, emissive:0x28eaff, emissiveIntensity:1.8, roughness:.25});
  const whiteLight = new T.MeshBasicMaterial({color:0xf0f7ff});
  const dark = new T.MeshStandardMaterial({color:0x34312e,roughness:.5});
  const mesh = (geo,mat,parent=scene) => { const m=new T.Mesh(geo,mat);m.castShadow=true;m.receiveShadow=true;parent.add(m);return m; };
  const box=(w,h,d,mat,x,y,z,parent=scene)=>{const m=mesh(new T.BoxGeometry(w,h,d),mat,parent);m.position.set(x,y,z);return m;};
  function perimeter(rx,rz,cy=0,exponent=2.6,n=128){let a=[];for(let i=0;i<n;i++){const t=i/n*Math.PI*2,c=Math.cos(t),s=Math.sin(t);a.push([rx*Math.sign(c)*Math.pow(Math.abs(c),2/exponent),cy+rz*Math.sign(s)*Math.pow(Math.abs(s),2/exponent)]);}return a;}
  function loft(rings,mat,parent=product,reverse=true){const n=rings[0].points.length,pos=[],uv=[],indices=[];for(let j=0;j<rings.length;j++){for(let i=0;i<n;i++){let [x,z]=rings[j].points[i];pos.push(x,rings[j].y,z);uv.push(i/n,j/(rings.length-1));}}for(let j=0;j<rings.length-1;j++)for(let i=0;i<n;i++){let a=j*n+i,b=j*n+(i+1)%n,c=(j+1)*n+i,d=(j+1)*n+(i+1)%n;if(reverse)indices.push(a,c,b,b,c,d);else indices.push(a,b,c,b,d,c);}const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(pos,3));g.setAttribute('uv',new T.Float32BufferAttribute(uv,2));g.setIndex(indices);g.computeVertexNormals();return mesh(g,mat,parent);}
  const rings=[
    {y:.025,points:perimeter(.166,.258,.025,2.7)},
    {y:.04,points:perimeter(.178,.277,.025,2.7)},
    {y:.12,points:perimeter(.188,.299,.025,2.7)},
    {y:.28,points:perimeter(.201,.323,.025,2.65)},
    {y:.385,points:perimeter(.204,.333,.025,2.65)},
    {y:.415,points:perimeter(.20,.330,.025,2.65)},
    {y:.425,points:perimeter(.192,.319,.025,2.65)},
  ];
  // Exterior and rounded rim form a continuous, open ceramic shell.
  loft(rings,ceramic);
  loft([{y:.425,points:perimeter(.192,.319,.025,2.65)},{y:.428,points:perimeter(.172,.278,.048,2.4)},{y:.418,points:perimeter(.147,.238,.065,2.3)}],ceramic);
  loft([
    {y:.418,points:perimeter(.147,.238,.065,2.3)},
    {y:.385,points:perimeter(.143,.226,.065,2.3)},
    {y:.305,points:perimeter(.121,.177,.057,2.1)},
    {y:.25,points:perimeter(.079,.112,.035,2)},
    {y:.225,points:perimeter(.050,.071,.015,2)},
    {y:.220,points:perimeter(.036,.051,.008,2)},
  ],ceramic,product,true);
  let water=mesh(new T.CircleGeometry(.046,64),new T.MeshPhysicalMaterial({color:0xadcbd4,roughness:.06,metalness:.15,transparent:true,opacity:.9}),product);water.rotation.x=-Math.PI/2;water.scale.set(.8,1.15,1);water.position.set(0,.222,.01);water.receiveShadow=false;
  const drain=mesh(new T.CircleGeometry(.031,48),dark,product);drain.rotation.x=-Math.PI/2;drain.position.set(0,.217,.008);
  function shapeFrom(points){const s=new T.Shape();points.forEach(([x,z],i)=>i?s.lineTo(x,-z):s.moveTo(x,-z));s.closePath();return s;}
  function flatShape(points,depth,mat,y,parent=product,hole=null){const s=shapeFrom(points);if(hole){const p=new T.Path();[...hole].reverse().forEach(([x,z],i)=>i?p.lineTo(x,-z):p.moveTo(x,-z));p.closePath();s.holes.push(p);}const g=new T.ExtrudeGeometry(s,{depth,bevelEnabled:true,bevelSegments:4,steps:1,bevelSize:.004,bevelThickness:.004,curveSegments:64});g.rotateX(-Math.PI/2);const m=mesh(g,mat,parent);m.position.y=y;return m;}
  // Seat is separate from the moving lid, with a true central opening.
  flatShape(perimeter(.198,.274,.087,2.6),.012,seatMat,.434,product,perimeter(.143,.220,.092,2.3));
  // Fixed rear electronics housing and smoked glass deck.
  flatShape(perimeter(.202,.076,-.244,3.8),.027,seatMat,.425);
  flatShape(perimeter(.201,.073,-.244,3.8),.007,glass,.459);
  // A subtle row of display marks, deliberately not promising specific settings.
  for(let i=0;i<6;i++){const ring=mesh(new T.TorusGeometry(.006,.0008,6,20),whiteLight,product);ring.rotation.x=Math.PI/2;ring.position.set(-.043+i*.017,.471,-.253);}
  for(let i=0;i<3;i++)box(.011,.0008,.002,whiteLight,-.02+i*.02,.471,-.23,product);
  // Chrome knob on left, aligned with product's rear control unit.
  const knob=mesh(new T.CylinderGeometry(.021,.021,.009,64),chrome,product);knob.rotation.z=Math.PI/2;knob.position.set(-.207,.435,-.222);
  const knobRing=mesh(new T.TorusGeometry(.023,.0014,8,48),cyan,product);knobRing.rotation.y=Math.PI/2;knobRing.position.set(-.209,.435,-.222);
  for(let i=0;i<3;i++)box(.003,.004,.033,cyan,-.206,.439+i*.007,-.279,product);
  // Hinges remain fixed. Only the solid cover rotates around this axis.
  for(let xx of [-.145,.145]){let h=mesh(new T.CylinderGeometry(.009,.009,.026,24),chrome,product);h.rotation.z=Math.PI/2;h.position.set(xx,.462,-.185);}
  const lid=new T.Group();lid.position.set(0,.464,-.185);product.add(lid);
  flatShape(perimeter(.201,.281,.265,2.6),.012,seatMat,0,lid);
  for(let xx of [-.105,.105]){let pad=mesh(new T.CylinderGeometry(.011,.011,.0025,24),dark,lid);pad.position.set(xx,-.004,.405);}
  // Interior glow is restrained and matches visible reference lighting.
  const bowlGlow=new T.PointLight(0x8185ff,.10,.42,2);bowlGlow.position.set(0,.365,-.10);product.add(bowlGlow);
  const innerLED=box(.028,.003,.004,new T.MeshBasicMaterial({color:0x829cff}),0,.405,-.155,product);
  // Procedural tactile materials avoid external texture dependencies.
  function texture(kind){const c=document.createElement('canvas');c.width=c.height=512;const k=c.getContext('2d');k.fillStyle=kind==='wood'?'#6a4229':'#b6a086';k.fillRect(0,0,512,512);let seed=37;const rand=()=>{seed=(seed*16807)%2147483647;return (seed-1)/2147483646;};for(let i=0;i<14000;i++){const a=rand(),b=rand();k.fillStyle=kind==='wood'?`rgba(${35+Math.floor(rand()*45)},22,10,${rand()*.15})`:`rgba(${rand()>.5?'255,244,222':'65,43,25'},${rand()*.08})`;k.fillRect(a*512,b*512,kind==='wood'?.4+rand()*2:rand()*5,kind==='wood'?15+rand()*90:rand()*2);}if(kind!=='wood'){k.lineWidth=.5;for(let i=0;i<90;i++){k.strokeStyle='rgba(67,46,28,.055)';k.beginPath();let y=rand()*512;k.moveTo(0,y);for(let x=0;x<520;x+=12){y+=(rand()-.5)*3;k.lineTo(x,y);}k.stroke();}}const tx=new T.CanvasTexture(c);tx.colorSpace=T.SRGBColorSpace;tx.wrapS=tx.wrapT=T.RepeatWrapping;tx.repeat.set(kind==='wood'?2:3,kind==='wood'?1:3);tx.anisotropy=8;return tx;}
  const stone=new T.MeshStandardMaterial({color:0xc4b49a,map:texture('stone'),roughness:.74});
  const wood=new T.MeshStandardMaterial({color:0xb17a4d,map:texture('wood'),roughness:.39});
  const brass=new T.MeshStandardMaterial({color:0x9d7847,roughness:.28,metalness:.9});
  const grout=new T.MeshStandardMaterial({color:0x8f7c65,roughness:.9});
  box(6,.04,6,stone,0,-.02,1.5);
  box(6,3.2,.06,stone,0,1.6,-.405);
  for(let xx=-3;xx<=3;xx+=.9){box(.002,3.15,.002,grout,xx,1.57,-.373);box(.002,.001,5.8,grout,xx,.001,1.6);}
  for(let yy=.7;yy<3.2;yy+=.7)box(6,.0015,.002,grout,0,yy,-.373);
  for(let zz=.5;zz<4.5;zz+=.9)box(6,.001,.002,grout,0,.001,zz);
  // Floating walnut vanity and a simple inset basin to the product's left.
  box(.78,.36,.48,wood,-.78,.49,-.10);
  box(.82,.045,.52,stone,-.78,.692,-.10);
  box(.70,.006,.008,dark,-.78,.48,.144);
  for(let i=0;i<18;i++)box(.003,.33,.006,wood,-1.145+i*.043,.49,.143);
  const basin=mesh(new T.CylinderGeometry(.145,.12,.052,80,1,true),ceramic);basin.scale.z=.75;basin.position.set(-.78,.74,-.09);
  const basinBottom=mesh(new T.CircleGeometry(.12,64),ceramic);basinBottom.rotation.x=-Math.PI/2;basinBottom.scale.y=.75;basinBottom.position.set(-.78,.717,-.09);
  box(.018,.19,.018,brass,-.78,.80,-.277);box(.018,.018,.125,brass,-.78,.887,-.22);
  // Mirror with a warm integrated edge strip.
  const edge=new T.MeshStandardMaterial({color:0xffd594,emissive:0xffc575,emissiveIntensity:2});
  let mirrorRim=mesh(new T.TorusGeometry(.31,.008,12,100),edge);mirrorRim.position.set(-.78,1.22,-.359);
  let mirror=mesh(new T.CircleGeometry(.303,100),new T.MeshPhysicalMaterial({color:0xa9aaa5,metalness:1,roughness:.08}));mirror.position.set(-.78,1.22,-.363);
  // Small ceramic vase and foliage provide scale without obscuring product.
  const vase=mesh(new T.CylinderGeometry(.035,.045,.12,36),new T.MeshStandardMaterial({color:0xddd0b7,roughness:.8}));vase.position.set(-1.06,.776,-.08);
  const green=new T.MeshStandardMaterial({color:0x52604a,roughness:.9,side:T.DoubleSide});
  for(let i=0;i<7;i++){const a=i*2.4;const stem=mesh(new T.CylinderGeometry(.0012,.0015,.22,6),green);stem.position.set(-1.06+Math.sin(a)*.015,.93,-.08+Math.cos(a)*.014);stem.rotation.z=Math.sin(a)*.27;for(let j=0;j<3;j++){const leaf=mesh(new T.SphereGeometry(.013,10,7),green);leaf.scale.set(.6,2.7,.16);leaf.position.set(-1.06+Math.sin(a)*(.02+j*.012),.89+j*.04,-.08+Math.cos(a)*.024);leaf.rotation.z=-Math.sin(a)*.8;}}
  // Vertical accent at far right and soft window illumination.
  box(.012,2.7,.012,edge,.71,1.35,-.36);
  const hemi=new T.HemisphereLight(0xfff1dd,0x7c6853,.6);scene.add(hemi);
  const sun=new T.DirectionalLight(0xffedd7,2.6);sun.position.set(2.4,3.3,2.6);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);sun.shadow.camera.left=-2;sun.shadow.camera.right=2;sun.shadow.camera.top=2;sun.shadow.camera.bottom=-2;sun.shadow.normalBias=.015;sun.shadow.bias=-.0004;sun.target.position.set(0,.3,0);scene.add(sun,sun.target);
  const fill=new T.SpotLight(0xffffff,8,6,Math.PI*.32,.6,2);fill.position.set(-1.4,2.4,2);fill.target.position.set(0,.4,0);scene.add(fill,fill.target);
  const warm=new T.PointLight(0xffc385,.25,2.3,2);warm.position.set(-.7,1.1,-.20);scene.add(warm);
  const camera=new T.PerspectiveCamera(35,9/16,.01,50);camera.position.set(.85,.95,1.65);camera.lookAt(0,.5,0);
  const target=new T.Vector3(0,.49,0);
  const smooth=v=>{v=Math.min(1,Math.max(0,v));return v*v*(3-2*v);};
  function update(t){let angle=smooth((t-2)/4)*Math.PI*100/180;if(t>18)angle=(1-smooth((t-18)/3))*Math.PI*100/180;lid.rotation.x=-angle;bowlGlow.intensity=.05+.07*Math.sin(angle);innerLED.visible=angle>.12;}
  update(0);
  return {scene,product,lid,update,camera,target};
}
