import * as T from 'three';
const v=(a)=>a.isVector3?a:new T.Vector3(...a);
export const Ell=(c,r,rot,o={})=>{c=v(c);const R=Math.max(...r);const m=rot?new T.Matrix3().setFromMatrix4(new T.Matrix4().makeRotationFromEuler(new T.Euler(...rot)).transpose()):null;const e=m&&m.elements;
 return{...o,min:c.clone().subScalar(R),max:c.clone().addScalar(R),f(x,y,z){x-=c.x;y-=c.y;z-=c.z;if(e){const a=e[0]*x+e[3]*y+e[6]*z,b=e[1]*x+e[4]*y+e[7]*z,d=e[2]*x+e[5]*y+e[8]*z;x=a;y=b;z=d}
 const k0=Math.hypot(x/r[0],y/r[1],z/r[2]),k1=Math.hypot(x/r[0]/r[0],y/r[1]/r[1],z/r[2]/r[2]);return k1<1e-6?-Math.min(...r):k0*(k0-1)/k1}}};
export const Cap=(a,b,ra,rb=ra,o={})=>{a=v(a);b=v(b);const R=Math.max(ra,rb),d=b.clone().sub(a),L=d.lengthSq()||1e-9;
 return{...o,min:a.clone().min(b).subScalar(R),max:a.clone().max(b).addScalar(R),f(x,y,z){x-=a.x;y-=a.y;z-=a.z;let h=(x*d.x+y*d.y+z*d.z)/L;h=h<0?0:h>1?1:h;return Math.hypot(x-d.x*h,y-d.y*h,z-d.z*h)-(ra+(rb-ra)*h)}}};
export const Box=(c,h,r=.02,rot,o={})=>{c=v(c);const R=Math.hypot(...h);const m=rot?new T.Matrix4().makeRotationFromEuler(new T.Euler(...rot)).transpose():null;const e=m&&m.elements;
 return{...o,min:c.clone().subScalar(R),max:c.clone().addScalar(R),f(x,y,z){x-=c.x;y-=c.y;z-=c.z;if(e){const a=e[0]*x+e[4]*y+e[8]*z,b=e[1]*x+e[5]*y+e[9]*z,d=e[2]*x+e[6]*y+e[10]*z;x=a;y=b;z=d}
 const qx=Math.abs(x)-h[0]+r,qy=Math.abs(y)-h[1]+r,qz=Math.abs(z)-h[2]+r;return Math.hypot(Math.max(qx,0),Math.max(qy,0),Math.max(qz,0))+Math.min(Math.max(qx,qy,qz),0)-r}}};
export const Path=(pts,ra,rb=ra,o={})=>pts.slice(1).map((p,i)=>{const n=pts.length-1;return Cap(pts[i],p,ra+(rb-ra)*i/n,ra+(rb-ra)*(i+1)/n,o)});
export function sculpt(prims,k=.04,cell=.012){prims=prims.flat(9);
 const mn=new T.Vector3(1e9,1e9,1e9),mx=mn.clone().negate();for(const p of prims)if(!p.sub){mn.min(p.min);mx.max(p.max)}mn.subScalar(cell*3);mx.addScalar(cell*3);
 const nx=Math.ceil((mx.x-mn.x)/cell)+1,ny=Math.ceil((mx.y-mn.y)/cell)+1,nz=Math.ceil((mx.z-mn.z)/cell)+1;
 const F=(x,y,z)=>{let d=1e3;for(const p of prims){const q=p.f(x,y,z),kk=p.k??k;if(p.sub){const h=Math.max(kk-Math.abs(-q-d),0)/kk;d=Math.max(d,-q)+h*h*kk*.25}else{const h=Math.max(kk-Math.abs(q-d),0)/kk;d=Math.min(d,q)-h*h*kk*.25}}return d};
 const g=new Float32Array(nx*ny*nz);let i=0;for(let z=0;z<nz;z++)for(let y=0;y<ny;y++)for(let x=0;x<nx;x++)g[i++]=F(mn.x+x*cell,mn.y+y*cell,mn.z+z*cell);
 const id=new Int32Array(nx*ny*nz).fill(-1),P=[],N=[],I=[],at=(x,y,z)=>x+nx*(y+ny*z);
 for(let z=0;z<nz-1;z++)for(let y=0;y<ny-1;y++)for(let x=0;x<nx-1;x++){let sx=0,sy=0,sz=0,n=0,m=0;const c=[];for(let q=0;q<8;q++){const w=g[at(x+(q&1),y+(q>>1&1),z+(q>>2))];c.push(w);if(w<0)m|=1<<q}if(!m||m===255)continue;
  for(let a=0;a<8;a++)for(const b of[1,2,4])if(!(a&b)){const u=c[a],w=c[a|b];if((u<0)!==(w<0)){const t=u/(u-w);sx+=(a&1)+(b===1?t:0);sy+=(a>>1&1)+(b===2?t:0);sz+=(a>>2)+(b===4?t:0);n++}}
  const px=mn.x+(x+sx/n)*cell,py=mn.y+(y+sy/n)*cell,pz=mn.z+(z+sz/n)*cell;id[at(x,y,z)]=P.length/3;P.push(px,py,pz);const e=cell*.6,a=F(px+e,py,pz)-F(px-e,py,pz),b=F(px,py+e,pz)-F(px,py-e,pz),d=F(px,py,pz+e)-F(px,py,pz-e),l=Math.hypot(a,b,d)||1;N.push(a/l,b/l,d/l)}
 for(let z=1;z<nz-1;z++)for(let y=1;y<ny-1;y++)for(let x=1;x<nx-1;x++){const s=g[at(x,y,z)]<0;const q=(a,b,c,d,f)=>{if(f)I.push(a,b,c,a,c,d);else I.push(a,c,b,a,d,c)};
  if(s!==g[at(x+1,y,z)]<0)q(id[at(x,y-1,z-1)],id[at(x,y,z-1)],id[at(x,y,z)],id[at(x,y-1,z)],s);
  if(s!==g[at(x,y+1,z)]<0)q(id[at(x-1,y,z-1)],id[at(x-1,y,z)],id[at(x,y,z)],id[at(x,y,z-1)],s);
  if(s!==g[at(x,y,z+1)]<0)q(id[at(x-1,y-1,z)],id[at(x,y-1,z)],id[at(x,y,z)],id[at(x-1,y,z)],s)}
 const G=new T.BufferGeometry();G.setAttribute('position',new T.Float32BufferAttribute(P,3));G.setAttribute('normal',new T.Float32BufferAttribute(N,3));G.setIndex(I);return G}
