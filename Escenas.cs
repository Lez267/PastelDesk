// Escenas originales de PastelDesk: cada una es una fórmula, sin imágenes de nadie.
// Todas dependen del color (H), de la variante (S) y del tiempo (T), así que sirven quietas o animadas.
// tn(oscuro, claro): cada escena tiene dos versiones con su propia luz.
using System;

static class Scenes
{
    public static readonly string[] Names = { "Burbujas", "Seda", "Lago", "Globos", "Mosaico", "Dunas", "Papel", "Horizonte", "Planeta" };
    public static string Source(int s) { return Common + All[s] + Main; }

    // Posiciones que se calculan una vez por cuadro
    public static void Fill(Look k, double asp, double time, float[] o)
    {
        var rnd = new Random(k.Seed * 31 + k.Style * 7 + 5); Func<double, double, double> R = (a, b) => a + (b - a) * rnd.NextDouble(); Action<int, double, double, double, double> put = (i, a, b, c, d) => { i = 8 + i * 4; o[i] = (float)a; o[i + 1] = (float)b; o[i + 2] = (float)c; o[i + 3] = (float)d; };
        if (k.Style != 0) { for (int i = 0; i < 32; i++) put(i, R(0, 1), R(0, 1), R(0, 1), R(0, 1)); return; }
        // Burbujas: de la más grande a la más chica, sin encimarse
        double[] rad = { .205, .150, .118, .096, .080, .066, .056, .048, .042, .037, .033, .029, .026, .023, .020, .018, .016, .014, .012, .010 }, px = new double[20], py = new double[20];
        for (int i = 0; i < 20; i++)
        {
            for (int n = 0; n < 300; n++) { px[i] = asp * R(-.47, .47); py[i] = R(-.42, .42); bool ok = true; for (int j = 0; j < i && ok; j++) ok = Math.Sqrt((px[i] - px[j]) * (px[i] - px[j]) + (py[i] - py[j]) * (py[i] - py[j])) > (rad[i] + rad[j]) * (n < 200 ? 1.16 : 1.02) + .012; if (ok) break; }
            double p = R(0, 6.28), q = R(.5, 1), am = .008 + .010 * R(0, 1); put(i, px[i] + am * Math.Sin(time * .35 * q + p), py[i] + am * Math.Cos(time * .28 * q + p * 1.7), p, rad[i]);
        }
        for (int i = 20; i < 32; i++) put(i, asp * R(-.55, .55), R(-.52, .52), R(.03, .15), R(.25, 1));
    }

    const string Common = @"
cbuffer K:register(b0){float4 A;float4 B;float4 D[32];float4 E;}
Texture2D Z:register(t0);
#define T B.x
#define H B.y
#define S B.z
#define DK dk
#define tn(a,b) (DK?(a):(b))
static float asp;
static bool dk;
float3 hsl(float h,float s,float l){float3 k=fmod(float3(0,8,4)+h/30+120,12);return l-s*min(l,1-l)*clamp(min(k-3,9-k),-1,1);}
float h1(float n){uint q=asuint(n*1.37+S*.071+3.1);q=(q^(q>>15))*2246822519u;q=(q^(q>>13))*3266489917u;q^=q>>16;return q/4294967295.0;}
float h2(float2 p){int2 q=int2(floor(p));uint n=uint(q.x)*374761393u+uint(q.y)*668265263u+uint(S)*1274126177u;n=(n^(n>>13))*1274126177u;n^=n>>16;return n/4294967295.0;}
float ns(float2 p){float2 i=floor(p),f=p-i;f=f*f*f*(f*(f*6-15)+10);return lerp(lerp(h2(i),h2(i+float2(1,0)),f.x),lerp(h2(i+float2(0,1)),h2(i+1),f.x),f.y);}
float fbm(float2 p,int n){float a=.5,v=0;for(int i=0;i<n;i++){v+=a*ns(p);p=mul(float2x2(1.6,1.2,-1.2,1.6),p)+7.3;a*=.5;}return v;}
float2 rot(float2 p,float a){float s=sin(a),c=cos(a);return float2(p.x*c-p.y*s,p.x*s+p.y*c);}
float ss2(float a,float b,float x){return smoothstep(a,b,x);}
float stars(float2 p,float d){float2 g=p*d,i=floor(g);float r=h2(i+17);float2 c=float2(h2(i+3),h2(i+91))*.7+.15;float l=length(g-i-c);float b=r>.80?(r-.80)*5:0;return b*b*exp(-l*l*(r>.985?55:150))*(.75+.25*sin(T*(1+r*2)+r*40));}
float3 studio(float3 r,float3 lo,float3 hi){float3 c=lerp(lo,hi,ss2(-.9,1,r.y));c+=hi*1.5*ss2(.72,.86,dot(r,normalize(float3(-.55,.72,.42))));c+=hi*.8*ss2(.10,.03,abs(r.x-.62))*ss2(-.7,.1,r.y)*ss2(-.2,.4,r.z);return c;}
";
    // Bordes suaves: varias muestras por punto, giradas. Animado (B.w negativo), solo se repiten los puntos que están en un borde
    const string Main = @"
float3 at(float2 q){float r=length(q-E.xy)-E.z;dk=(A.z>.5)!=(r<0&&E.z>0);float3 s=saturate(scene(q));if(E.z>0)s=saturate(s+hsl(H+30,.9,.7)*(.55*exp(-abs(r)*70)+.18*exp(-abs(r)*14)));return s;}
float4 PS(float4 p:SV_Position):SV_Target{asp=A.x/A.y;int n=(int)abs(B.w);float3 c=0;
if(B.w<0){int2 k=int2(p.xy),m=int2(A.xy)-1;float3 o=Z.Load(int3(k,0)).rgb,lo=o,hi=o;[unroll]for(int y=-1;y<2;y++)[unroll]for(int x=-1;x<2;x++)if(x!=0||y!=0){float3 v=Z.Load(int3(clamp(k+int2(x,y),0,m),0)).rgb;lo=min(lo,v);hi=max(hi,v);}float3 g=hi-lo;if(max(g.x,max(g.y,g.z))<.06)return float4(o*(1-E.w),1);}
[loop]for(int j=0;j<n;j++)[loop]for(int i=0;i<n;i++){float2 u=(float2(i,j)+.5+(n>1?(float2(j,i)+.5)/n-.5:0))/n;float3 s=at((p.xy-.5+float2(0,A.w)+u)/A.y);c+=s*s;}c=sqrt(c/(n*n))*(1-E.w);
c+=(h2(p.xy+float2(0,A.w)+501)-.5)/255.0;return float4(c,1);}";
    static readonly string[] All = {
// Burbujas: burbujas de jabón con reflejos y colores que se mueven
@"
float3 scene(float2 q){float2 p=q-float2(asp*.5,.5);p.y=-p.y;float3 c;float g=exp(-dot(p-float2(.5,-.35),p-float2(.5,-.35))*4);
if(DK){c=lerp(hsl(H+4,.58,.21),hsl(H-16,.66,.045),ss2(0,1.05,length((p-float2(-.25,.2))*float2(.8,1))));c+=hsl(H+56,.75,.5)*.17*g;}else{c=lerp(hsl(H+8,.90,.95),hsl(H-14,.74,.79),ss2(0,1.15,length((p-float2(-.35,.28))*float2(.75,1))));c=lerp(c,hsl(H+62,.95,.89),.80*g);}
float2 rp=p-float2(-asp*.42,.72);float ra=atan2(rp.x,-rp.y);float ray=ns(float2(ra*7+T*.02,3))*.6+ns(float2(ra*17-T*.03,8))*.4;c+=tn(hsl(H-10,.7,.6)*.16,.10)*ss2(.42,.85,ray)*exp(-length(rp)*1.1);
for(int i=20;i<32;i++){float d=length(p-D[i].xy-float2(sin(T*.1+i),cos(T*.08+i*2))*.03)/D[i].z;float a=ss2(1,.90,d)*(.45+.55*ss2(.55,1,d));if(DK)c+=hsl(H+(i%3-1)*45,.8,.6)*a*.060*D[i].w;else c=lerp(c,hsl(H+(i%3-1)*40,.95,.96),a*.34*D[i].w);}
[loop]for(int b=19;b>=0;b--){float2 o=p-D[b].xy;float R=D[b].w,d=length(o)/R;if(d>1.6)continue;float w=1.6/A.y/R;if(DK)c+=hsl(H+20,.85,.6)*.09*exp(-max(d-1,0)*7)*ss2(1.6,1.2,d)*step(1,d);else c*=1-.05*exp(-max(d-1,0)*9)*step(1,d);if(d>1+w)continue;
float z=sqrt(saturate(1-d*d));float2 n=o/R;float fl=fbm(n*1.25+float2(b*3.1,T*.05+D[b].z),3),t=(1-z)*1.25+fl*1.5+n.y*.35;float3 ir=hsl(H+14+68*sin(6.28*t),.95,tn(.64,.76));float rim=pow(saturate(d),5);float e=ss2(1+w,1-w,d);
float al=e*(tn(.09,.13)+.80*rim*(.62+.38*sin(t*8.5)));float3 fc=lerp(ir,1,tn(.05,.18)*rim);if(DK)c=c*(1-al*.35)+fc*al*.95;else c=lerp(c,fc,al);c+=e*tn(.035,.10)*ss2(-.2,.9,n.y);
float2 N=n/max(d,.001);float k1=acos(clamp(dot(N,normalize(float2(-.72,.70))),-1,1)),k2=acos(clamp(dot(N,normalize(float2(.70,-.72))),-1,1));
float hl=ss2(.055,.015,abs(d-.79-.02*cos(k1*3)))*ss2(.62,.42,k1)+ss2(.055,.03,length(n-float2(-.20,.80)*.98))*.9;hl+=.55*ss2(.035,.008,abs(d-.86))*ss2(.72,.2,k2)+.25*ss2(.30,.0,length(n-float2(-.42,.44)));c=lerp(c,1,saturate(hl)*e*tn(.80,.92));}
return c;}",
// Seda: tela satinada con pliegues e hilos finos
@"
float hgt(float2 p,out float2 w){p=rot(p,.5+h1(1)*.5)*1.25+float2(h1(2),h1(3))*9;float t=T*.10;for(int i=1;i<7;i++){float f=i;p.x+=.62/f*sin(f*1.35*p.y+t*1.3+f*1.7+S);p.y+=.55/f*cos(f*1.25*p.x+t+f*2.3);}w=p;return sin(p.x*1.6+p.y*1.1)*.5+.32*sin(p.y*2.3-p.x*.7)+.10*sin(p.x*5.2);}
float3 scene(float2 q){float2 w,z;float e=.0016,h=hgt(q,w);float3 N=normalize(float3(h-hgt(q+float2(e,0),z),h-hgt(q+float2(0,e),z),e*3.4));float3 L=normalize(float3(-.55,-.6,.62)),L2=normalize(float3(.8,.35,.45));
float v=h*.5+.5,df=saturate(dot(N,L)*.6+.4),f=pow(1-saturate(N.z),2);float3 c=lerp(tn(hsl(H-16,.75,.06),hsl(H-10,.52,.50)),tn(hsl(H,.74,.32),hsl(H,.70,.79)),ss2(.08,.85,df));c=lerp(c,tn(hsl(H+52,.82,.50),hsl(H+56,.85,.80)),ss2(.45,1,v)*.62*df);c=lerp(c,tn(hsl(H-46,.80,.32),hsl(H-44,.68,.72)),ss2(.45,0,v)*.55);
float th=.5+.5*sin((w.x*1.6+w.y*1.1)*95);c*=.995+.009*th;float3 V=float3(0,0,1);float sp=pow(saturate(dot(N,normalize(L+V))),26),s2=pow(saturate(dot(N,normalize(L2+V))),50);
c+=(hsl(H-18,.85,.86)*sp*.62*(.98+.03*th)+hsl(H+70,.9,.75)*s2*.55)*tn(1,.42);c+=hsl(H+40,.9,.6)*f*tn(.16,.05);float g=h2(q*9000);c*=.985+.03*g;float2 u=(q-float2(asp*.5,.5))/float2(asp,1);return c*(1.06-tn(.55,.16)*dot(u,u)*1.6);}",
// Lago: montañas, bruma, sol, pinos y reflejo en el agua
@"
float ridge(float x,int i){float s=1.1+i*.55;float2 p=float2(x*s+h1(i+5)*40,i*3.7);float a=0,w=.5;for(int k=0;k<7;k++){float n=1-abs(ns(p)*2-1);a+=w*n*n;p=p*2.03+1.7;w*=.47;}return a;}
float rock(float2 p){float a=0,w=.55;for(int k=0;k<6;k++){float n=1-abs(ns(p)*2-1);a+=w*n*n;p=mul(float2x2(1.62,1.12,-1.12,1.62),p)+3.1;w*=.5;}return a;}
float pine(float2 p,float sc,float base){float m=0;[unroll]for(int k=0;k<2;k++){float u=p.x/sc+k*.5;float i=floor(u),f=frac(u)-.5;float r=h1(i*3.1+k*51+sc*900);f+=(r-.5)*.35;float ht=sc*(2.0+2.6*r*r+1.2*r);float y=(base+.012*sin(i*.7)-p.y)/ht;float lay=y<0?0:frac(y*9);float wd=(1-y)*(.40-.17*lay)+.012;m=max(m,ss2(.03,-.01,abs(f)-wd)*step(-.2,y)*step(y,1.02));}return m;}
float2 sunp(float hz){return float2(asp*(.28+.44*h1(1)),hz*tn(.27+.10*h1(2),.36+.14*h1(2)));}
float3 sky(float2 q,float hz){float y=q.y/hz;float2 sn=sunp(hz);float d=length(q-sn);float3 c;float cl=fbm(float2(q.x*1.5+T*.008,q.y*tn(7.5,4.6))+h1(3)*20,6);
if(DK){c=lerp(hsl(H-14,.62,.045),hsl(H-2,.58,.15),ss2(0,.62,y));c=lerp(c,hsl(H+34,.55,.36),ss2(.45,1.05,y));c+=stars(q,40)*ss2(.8,.1,y)*1.2+stars(q+3,85)*ss2(.8,0,y)*.7+stars(q+8,150)*ss2(.7,0,y)*.4;
for(int i=0;i<3;i++){float b=hz*(.50+.10*i)+.10*sin(q.x*(1.7+i*.6)+i*2+T*.06)+.10*(ns(float2(q.x*2.2+i*9+T*.03,i))-.5);float v=b-q.y;float s=ns(float2(q.x*26+i*5+sin(q.y*9)*.8+T*.12,i+3))*.6+.4*ns(float2(q.x*70+T*.2,i));c+=lerp(hsl(H-62,.88,.52),hsl(H+48,.85,.55),ss2(.02,.30,v))*exp(-max(v,0)*8.5)*ss2(-.014,.02,v)*(.25+.95*s)*tn(.52-.10*i,0);}
c+=hsl(H-30,.75,.72)*(.22*exp(-d*6)+.28*exp(-d*22));float R=.050,s2=ss2(R,R-.0016,d);float cr=fbm((q-sn)*42+4,5);c=lerp(c,lerp(hsl(H-20,.22,.70),hsl(H-10,.30,.96),ss2(.30,.62,cr)),s2);c=lerp(c,hsl(H+8,.42,.30),ss2(.52,.80,cl)*ss2(.25,.7,y)*.45);}
else{c=lerp(hsl(H-22,.74,.60),hsl(H-6,.80,.80),ss2(0,.62,y));c=lerp(c,hsl(H+64,.92,.90),ss2(.40,1.02,y));c+=hsl(H+72,.9,.8)*(.20*exp(-d*5)+.30*exp(-d*15));float R=.052;c=lerp(c,hsl(H+80,1,.97),ss2(R,R-.0016,d));
float m=ss2(.46,.66,cl);float l2=fbm(float2(q.x*1.5+T*.008+.05,q.y*4.6-.10)+h1(3)*20,6);c=lerp(c,lerp(hsl(H+20,.55,.80),hsl(H+60,.8,.985),saturate(.55+(cl-l2)*5)),m*.88*ss2(.02,.3,y));}
return c;}
float3 land(float2 q,float hz){float3 fog=tn(hsl(H+26,.48,.34),hsl(H+56,.80,.92));float3 c=0;bool hit=false;[loop]for(int i=5;i>=0;i--){float t=i/5.0;float am=lerp(.30,.13,t),bs=hz*(.58+.38*t);float y=bs-am*(ridge(q.x,i)-.34)*1.5;float d=q.y-y;if(d>0){float2 u=float2(q.x*8.5+i*5.3,q.y*7.5-i*2.1);float r=rock(u);float2 o=float2(tn(.055,-.055)*(h1(1)>.5?1:-1),.05);float lit=saturate(.46+(r-rock(u+o))*3.1);
float3 m=lerp(tn(hsl(H-8,.50,.17-.11*t),hsl(H-4,.34,.50-.18*t)),tn(hsl(H+4,.42,.44-.27*t),hsl(H+34,.50,.80-.28*t)),lit);if(i<4){float sn=ss2(.02,-.05,d-.03-.13*r+i*.035);m=lerp(m,lerp(tn(hsl(H-4,.42,.36),hsl(H-6,.55,.80)),tn(hsl(H-14,.45,.80),hsl(H+30,.7,.985)),lit),sn*(.92-.12*i));}
float mist=exp(-max(0,(hz*(.76+.27*t)-q.y))*10)*(.85-.55*t);m=lerp(m,fog,saturate(.50*(1-t)*(1-t)+mist*.72));c=m;hit=true;break;}}if(!hit)c=sky(q,hz);
float f=pine(q,.020,hz+.004);c=lerp(c,tn(hsl(H-8,.50,.055),hsl(H-14,.40,.30)),f*.95);
float2 k=(q-float2(asp*(.5+(h1(1)>.5?-.22:.22)),hz+.001))/.030;k.y=-k.y;float w=max(abs(k.x)-.62,abs(k.y-.30)-.32),rf=max(abs(k.x)*.72+k.y-1.12,.52-k.y);c=lerp(c,tn(hsl(H+16,.35,.09),hsl(H+30,.35,.36)),ss2(.03,-.03,w));c=lerp(c,tn(hsl(H-6,.30,.24),hsl(H+20,.45,.62)),ss2(.03,-.03,rf));float wi=max(abs(abs(k.x)-.30)-.12,abs(k.y-.32)-.13);c=lerp(c,hsl(42,1,tn(.68,.82)),ss2(.03,-.03,wi));c+=hsl(38,.95,.5)*tn(.55,0)*exp(-length(k-float2(0,.3))*1.7);return c;}
float3 scene(float2 q){float hz=.69;bool wa=q.y>hz;float k=saturate((q.y-hz)/(1-hz));float2 m=q;if(wa){float wv=(ns(float2(q.x*7,q.y*120-T*.5))-.5)*.016*(.25+k*1.6)+(ns(float2(q.x*22+T*.2,q.y*300-T))-.5)*.006*k;m=float2(q.x+wv,max(.002,hz-(q.y-hz)*1.45+wv*.8));}
float3 c=land(m,hz);if(wa){c=lerp(c*tn(float3(.80,.82,.88),float3(.93,.95,.98)),tn(hsl(H-4,.60,.07),hsl(H-10,.55,.58)),.16+.40*k);float sp=ss2(.72,.9,ns(float2(q.x*30,q.y*260-T*1.1)));c+=tn(hsl(H-20,.75,.78),hsl(H+72,.95,.9))*sp*.32*exp(-abs(q.x-sunp(hz).x)*5)*(1-k*.5);c+=tn(hsl(H+10,.6,.55),hsl(H+60,.6,.6))*.22*exp(-(q.y-hz)*90);}
float b=1.005-.05*ns(float2(q.x*2.2+4,1));float f=max(pine(q,.052,b),pine(q+float2(.37,0),.075,b+.03)*ss2(.18,.34,abs(q.x/asp-.5)));float3 fc=tn(hsl(H-14,.55,.020),hsl(H-20,.46,.17));c=lerp(c,fc,f);return lerp(c,fc*.9,ss2(b-.032,b-.024,q.y+.012*ns(float2(q.x*60,2))));}",
// Globos: globos aerostáticos sobre un valle con bruma
@"
float wd(float y){if(y>-.45)return sqrt(max(0,1-y*y));float s=-.45-y;return .893-.504*s-.23*s*s;}
void globo(inout float3 c,float2 u,int id,float px){if(abs(u.x)>1.15||u.y>1.15||u.y<-2.15)return;float h0=id%3==0?H-4:(id%3==1?H+60:H-46);float3 k1=hsl(h0,.76,tn(.44,.64)),k2=hsl(h0+14,.70,tn(.80,.94)),k3=hsl(id%3==0?H+62:(id%3==1?H-8:H+52),.88,tn(.62,.80));float3 L=normalize(float3(-.62,.52,.58));
if(u.y<-1.28&&u.y>-1.74){float m=saturate((-1.30-u.y)/.40),x=lerp(.235,.150,m);float d=min(abs(abs(u.x)-x),abs(abs(u.x)-x*.36))-.007;c=lerp(c,tn(hsl(H+20,.3,.40),hsl(H-6,.35,.36)),ss2(px,-px,d)*.9);}
float2 b=abs(u-float2(0,-1.84))-float2(.125,.085);float bd=length(max(b,0))+min(max(b.x,b.y),0)-.045;if(bd<px){float we=.86+.14*ss2(.3,.7,abs(frac(u.y*13+.5*step(.5,frac(u.x*9)))-.5)*2);float3 o=tn(hsl(H+66,.34,.30),hsl(H+62,.42,.52))*we*(1.12-.9*saturate(u.x*3+.35));o=lerp(o,tn(hsl(H+66,.45,.50),hsl(H+62,.55,.72)),ss2(-1.775,-1.755,u.y));if(DK)o+=hsl(38,.95,.5)*.22*ss2(-1.9,-1.72,u.y);c=lerp(c,o,ss2(px,-px,bd));}
if(DK)c+=hsl(38,1,.62)*exp(-length((u-float2(0,-1.42))*float2(1.6,1))*13)*(.75+.25*sin(T*5+id*2));
if(u.y>-1.36){float w=wd(u.y),d=u.y>-.45?length(u)-1:(abs(u.x)-w)*.86;if(d<px){float xn=clamp(u.x/max(w,.001),-1,1),ph=asin(xn),g=(ph+.35+id*.3+.10*sin(T*.12+id))/3.14159*8,gi=floor(g),gf=g-gi;float3 o=fmod(abs(gi),2)<.5?k1:k2;float aa=px*1.5;
float zz=u.y+.10-abs(gf-.5)*.30;o=lerp(o,k3,ss2(.17+aa,.17-aa,abs(zz)));o=lerp(o,k2,ss2(.045+aa,.045-aa,abs(zz)));o=lerp(o,k3,ss2(.86-aa,.86+aa,u.y)+ss2(-1.14+aa,-1.14-aa,u.y));
float ny=clamp(u.y,-.55,.995),sy=sqrt(1-ny*ny);float3 N=normalize(float3(xn*sy+(gf-.5)*.42*sqrt(1-xn*xn)*sy,ny,sqrt(1-xn*xn)*sy+.02));float df=saturate(dot(N,L)*.62+.38);o*=lerp(tn(hsl(H-18,.55,.34),hsl(H-14,.60,.66)),1.10,df);o*=1-.20*pow(abs(gf-.5)*2,12);
o+=tn(hsl(H-10,.7,.7)*.22,.22)*pow(1-N.z,3)*ss2(-.3,.7,dot(N,L));o+=pow(saturate(dot(N,normalize(L+float3(0,0,1)))),36)*tn(.16,.28);if(DK)o+=hsl(36+6*u.y,1,.56)*.62*exp(-(u.y+1.35)*1.25)*(.86+.14*sin(T*2.1+id*1.7))*(.5+.5*N.z);c=lerp(c,o,ss2(px,-px,d));}}}
float3 scene(float2 q){if(h1(1)>.5)q.x=asp-q.x;float px=1.0/A.y;float2 sn=float2(asp*.20,tn(.20,.47));float d=length(q-sn);float3 c;float cl=fbm(float2(q.x*1.25+T*.006,q.y*4.8)+h1(3)*20,6),cs=fbm(float2(q.x*1.25+T*.006+.05,q.y*4.8-.14)+h1(3)*20,6);
if(DK){c=lerp(hsl(H-14,.62,.050),hsl(H-2,.58,.16),ss2(0,.50,q.y));c=lerp(c,hsl(H+40,.56,.38),ss2(.42,.86,q.y));c+=stars(q,38)*ss2(.7,.1,q.y)*1.2+stars(q+3,85)*ss2(.65,0,q.y)*.7;c+=hsl(H-20,.7,.72)*(.16*exp(-d*7)+.22*exp(-d*24));float R=.046;float cr=fbm((q-sn)*42+4,5);c=lerp(c,lerp(hsl(H-20,.22,.72),hsl(H-10,.30,.96),ss2(.30,.62,cr)),ss2(R+px,R-px,d));c=lerp(c,lerp(hsl(H-6,.45,.17),hsl(H+30,.45,.42),saturate(.5+(cl-cs)*5)),ss2(.50,.74,cl)*.75*ss2(.05,.35,q.y));}
else{c=lerp(hsl(H-20,.80,.70),hsl(H,.84,.84),ss2(0,.50,q.y));c=lerp(c,hsl(H+64,.95,.89),ss2(.34,.80,q.y));c+=hsl(H+74,.95,.85)*(.18*exp(-d*4)+.30*exp(-d*13));c=lerp(c,hsl(H+78,1,.975),ss2(.050+px,.050-px,d));c=lerp(c,lerp(hsl(H+12,.60,.82),hsl(H+60,.8,.985),saturate(.58+(cl-cs)*5)),ss2(.46,.68,cl)*.88*ss2(.02,.22,q.y));}
float3 fog=tn(hsl(H+34,.48,.36),hsl(H+60,.82,.92));for(int i=0;i<6;i++){float t=i/5.0;float n=fbm(float2(q.x*(1.15+i*.42)+i*7.3+h1(5)*20,i*2.7),i<3?5:3);float y=.665+.058*i-(.23-.022*i)*(n-.42);if(i>=3)y-=(.006+.004*(i-3))*(ns(float2(q.x*(120-16*i),i))+.6*ns(float2(q.x*(260-30*i),i+4)));float e=q.y-y;float3 m=lerp(tn(hsl(H+16,.44,.28),hsl(H+30,.55,.82)),tn(hsl(H-14,.56,.060),hsl(H-14,.44,.40)),t);
m*=1+tn(.35,.10)*ss2(.05,0,e)*(1-t);m=lerp(m,fog,saturate(ss2(.0,.13,e)*(1-t)*.90+.42*(1-t)*(1-t)));c=lerp(c,m,ss2(-px,px,e));}
float2 P[6]={float2(.545,.200),float2(.895,.560),float2(.105,.640),float2(.430,.560),float2(.300,.330),float2(.690,.385)};float Q[6]={.026,.034,.040,.052,.088,.158};
for(int k=0;k<6;k++){float2 o=P[k]*float2(asp,1)+float2(h1(k+20)-.5,h1(k+30)-.5)*float2(.10,.05);o+=float2(.012*sin(T*.09+k*2),.007*sin(T*.33+k*1.3));float2 u=(q-o)/Q[k];u.y=-u.y;u=rot(u,.035*sin(T*.21+k));float3 g=c;globo(g,u,k,px/Q[k]);c=lerp(g,c,k<4?.30-.06*k:0);}
return c;}",
// Mosaico: baldosas geométricas con volumen, en tonos de un mismo color
@"
float3 ton(float r){r=frac(r)*8;if(r<1)return tn(hsl(H,.60,.10),hsl(H,.85,.95));if(r<2)return tn(hsl(H+4,.58,.18),hsl(H+4,.80,.88));if(r<3)return tn(hsl(H-6,.55,.28),hsl(H-6,.78,.78));if(r<4)return tn(hsl(H,.55,.40),hsl(H-8,.70,.62));if(r<5)return tn(hsl(H-10,.72,.70),hsl(H,.55,.42));if(r<6)return tn(hsl(H+62,.68,.52),hsl(H+62,.88,.80));if(r<7)return tn(hsl(H+72,.72,.74),hsl(H+72,.95,.91));return tn(hsl(H-52,.62,.36),hsl(H-52,.75,.76));}
void lay(inout float3 c,float d,float3 k,float px,float hi){float s=ss2(.13,-.02,d);c*=lerp(1,tn(.58,hsl(H-6,.60,.74)),s*hi*step(0,d));c=lerp(c,k,ss2(px,-px,d));}
float3 tile(float2 f,float2 id,float px,float2 g){float r=h2(id+11),r2=h2(id+37),r3=h2(id+71),r4=h2(id+97);int o=(int)(h2(id+53)*4);float2 p=f-.5;for(int i=0;i<o;i++)p=float2(-p.y,p.x);float2 L=float2(-.035,-.05);float3 a=ton(r2),b=ton(r2+.375),e=ton(r2+.625);float3 c=a*(1.04-.10*(f.x+f.y)*.5);float2 k=p+.5;float an=T*.12+r*6.28;
if(r<.14){for(int i=0;i<4;i++){float R=1.0-i*.24;lay(c,length(k)-R,i%2==0?b:(i==1?e:a),px,1);}}
else if(r<.27){float d=max(length(p-float2(.5,-.5))-1,length(p-float2(-.5,.5))-1);lay(c,d,b,px,1);float2 m=float2(p.x+p.y,p.x-p.y)*.7071;lay(c,max(d+.10,abs(m.y)-.020),e,px,.3);for(int v=-1;v<2;v++)lay(c,max(d+.11,abs(abs(m.y)-.45*(m.x-v*.22+.06))-.014),e,px,0);}
else if(r<.40){float A2=atan2(p.y,p.x)+an*.35;float n=r3>.5?8:12;float d=length(p)-(.36+.045*cos(A2*n));lay(c,d,b,px,1);lay(c,length(p)-.235,a,px,1);lay(c,length(p-.05*float2(cos(an),sin(an)))-.12,e,px,1);}
else if(r<.52){float2 m=frac(f*5)-.5;float2 mi=floor(f*5);float s=.12+.22*(.5+.5*sin((mi.x+mi.y*1.3)*.9+T*.5+r3*6));lay(c,(length(m)-s)/5,b,px,.55);}
else if(r<.64){float d=max(length(k-float2(0,.0))-1,0-min(k.x,k.y));lay(c,d,b,px,1);float s=abs(frac((k.x-k.y)*4)-.5)-.17;lay(c,max(d+.09,s/5.6),e,px,.4);}
else if(r<.76){float2 m=abs(p);float d=length(m-float2(.23,.23))-.225;d=min(d,max(m.x,m.y)-.21);lay(c,d,b,px,1);lay(c,length(p)-.13,e,px,1);for(int i=0;i<1;i++)lay(c,length(m-.235)-.085,a,px,.7);}
else if(r<.88){for(int i=0;i<3;i++){float y=(i-1)*.32;float d=length(float2(max(abs(p.x)-.31,0),p.y-y))-.118;lay(c,d,i==1?e:b,px,1);float s=.31*sin(T*.4+i*1.9+r3*6);lay(c,length(float2(p.x-s,p.y-y))-.082,i==1?b:a,px,.8);}}
else{float w=0;for(int i=0;i<5;i++){float y=k.y-.12-i*.20-.055*sin(k.x*6.283+T*.6+i*.8);lay(c,-y,i%2==0?b:(i==1?e:a),px,.9);}}
return c;}
float3 scene(float2 q){float n=5.0;float2 g=(q-float2(asp*.5,.5))*n+float2(200.5,200.5)+h1(1)*0;float2 id=floor(g);float sc=1;float2 b=floor(g/2);if(h2(b+400)>.80){id=b*2+.25;id=floor(id)+3000;g=g/2;sc=2;}float2 f=frac(g);float px=n/sc/A.y*.9;float3 c=tile(f,id,px,g);
float2 e=min(f,1-f)*sc;float m=min(e.x,e.y);c*=.80+.20*ss2(0,.035,m);c+=.10*ss2(.035,.0,min(f.x,f.y)*sc)*ss2(0,.008,min(f.x,f.y)*sc);c*=.975+.05*ns(q*420);float2 u=(q-float2(asp*.5,.5))/float2(asp,1);c*=tn(1.08,1.03)-tn(.42,.15)*dot(u+float2(.12,.16),u+float2(.12,.16))*2;return c;}",
// Dunas: desierto con la luz de lado, cresta afilada y arena ondulada
@"
float bump(float u){return pow(saturate(1-abs(u)),1.45);}
void dune(float2 q,int i,out float y,out float sh){float cw=.66+.13*i,am=.075+.034*i,bs=.615+.070*i+.006*i*i,o=i*.37+h1(i+3)*9;float k0=floor(q.x/cw+o),W=0,Y=0,S1=0;for(int j=-1;j<3;j++){float k=k0+j,r=h1(k*7+i*31+3),r2=h1(k*13+i*17+9);float cx=(k+.25+r*.5-o)*cw,hh=am*(.45+.75*r2),v=q.x-cx,b=hh*bump(v<0?v/(cw*1.25):v/(cw*.95));float w=exp(b/am*11);
float d=max(0,q.y-(bs-hh))/am,xs=cx+am*(.95*d+.34*sin(d*2.3+r*6)*d-.12*d*d);float s=ss2(-.0015-.05*d*am,.0015+.55*d*am,q.x-xs);W+=w;Y+=w*b;S1+=w*lerp(s,.42,ss2(.6,3.4,d));}y=bs-Y/W;sh=S1/W;}
float3 scene(float2 q){if(h1(1)>.5)q.x=asp-q.x;float px=1.0/A.y;float2 sn=float2(asp*(.24+.10*h1(2)),tn(.25,.43));float d=length(q-sn);float3 c;
if(DK){c=lerp(hsl(H-14,.64,.045),hsl(H-4,.60,.15),ss2(0,.45,q.y));c=lerp(c,hsl(H+36,.58,.40),ss2(.32,.74,q.y));float mw=fbm(rot(q,.7)*float2(1.4,4.2)+h1(4)*9,6);c+=hsl(H+20,.65,.55)*.30*ss2(.50,.85,mw)*ss2(.6,.1,q.y);c+=stars(q,36)*1.3*ss2(.62,.2,q.y)+stars(q+3,80)*.8*ss2(.62,.1,q.y)+stars(q+8,150)*.5*ss2(.6,0,q.y);c+=hsl(H-20,.7,.72)*(.16*exp(-d*6)+.25*exp(-d*20));float R=.058;float cr=fbm((q-sn)*34+4,5);c=lerp(c,lerp(hsl(H-20,.22,.70),hsl(H-10,.30,.96),ss2(.30,.62,cr)),ss2(R+px,R-px,d));}
else{c=lerp(hsl(H-18,.76,.72),hsl(H+8,.82,.85),ss2(0,.42,q.y));c=lerp(c,hsl(H+66,.95,.89),ss2(.28,.70,q.y));c+=hsl(H+74,.95,.85)*(.18*exp(-d*3.6)+.30*exp(-d*11));c=lerp(c,hsl(H+80,1,.975),ss2(.082+px,.082-px,d));float cl=fbm(float2(q.x*1.1+T*.006,q.y*9)+h1(3)*20,6);c=lerp(c,hsl(H+60,.8,.975),ss2(.50,.78,cl)*.62*ss2(.55,.25,q.y));}
float3 fog=tn(hsl(H+34,.50,.37),hsl(H+64,.88,.91));for(int i=0;i<6;i++){float t=i/5.0,y,s;dune(q,i,y,s);float e=q.y-y;if(e<-.004)continue;float3 a=lerp(tn(hsl(H+40,.46,.46),hsl(H+64,.86,.92)),tn(hsl(H+10,.50,.36),hsl(H+52,.74,.80)),t),b=lerp(tn(hsl(H+22,.46,.30),hsl(H+44,.62,.83)),tn(hsl(H-16,.62,.085),hsl(H-2,.50,.52)),t);float3 m=lerp(a,b,s);
float rp=sin((q.y+.30*(q.x-.5*asp)*(.10+.05*i)+.018*ns(q*float2(5,9)+i*7))*(620-82*i)+2.6*ns(q*float2(9,14)+i));m*=1+rp*.030*ss2(.01,.10,e)*(.45+.55*(1-s))*(.4+.6*t);m*=.975+.05*ns(q*A.y*.7);m+=tn(hsl(H+20,.6,.75)*.22,.12)*exp(-max(e,0)*230)*(1-s);m=lerp(m,fog,saturate(.55*(1-t)*(1-t)+.45*(1-t)*ss2(.02,.22,e)));c=lerp(c,m,ss2(-px,px,e));}
return c;}",
// Papel: paisaje de papel recortado, con luna, nubes, montañas y pinos
@"
float ed(float u,int i){float x=u+h1(i+3)*17;if(i<3){float cw=.50-.05*i,k0=floor(x/cw),y=0;for(int j=-1;j<2;j++){float k=k0+j,r=h1(k*5+i*41+2),r2=h1(k*11+i*23+6);float v=abs(x-(k+.25+r*.5)*cw)/(cw*(.60+.35*r2));float hh=(.24-.035*i)*(.45+.75*r2)*saturate(1-v);float g=max(.03-abs(hh-y),0);y=max(y,hh)+g*g/.12;}return -y-.016*(ns(float2(x*16,i))-.5)-.007*(ns(float2(x*41,i+5))-.5);}return -.17*(ns(float2(x*1.35,i*1.3))-.5)-.045*(ns(float2(x*3.3,i+9))-.5);}
float capa(float2 p,int i,float b){float d=p.y-ed(p.x,i)-b;if(i<4)return d;float k=i==4?15:(i==5?11:7.6);float o=h1(i+44)*9,x=p.x*k+o,c=floor(x),r=h1(c*3.3+i*19);if(r<.34)return d;float m=c+.5+(r-.67)*.25,ht=(.55+.75*r)/k*1.45,v=(ed((m-o)/k,i)+b+.012-p.y)/ht;if(v<0||v>1)return d;float w=(1-v)*(.37-.15*frac(v*3.4))+.004;return max(d,(w-abs(x-m))/k);}
float cd(float2 p,float s){p/=s;float d=length(p-float2(-.02,-.20))-.33;d=min(d,length(p-float2(-.36,-.06))-.23);d=min(d,length(p-float2(.34,-.08))-.25);d=min(d,length(float2(max(abs(p.x)-.52,0),p.y-.02))-.15);return d*s;}
void nube(inout float3 c,float2 p,float2 o,float s,int k,float px){o.x+=.02*sin(T*.07+k*2);c*=1-tn(.40,.17)*ss2(.030,-.020,cd(p-o-float2(.012,.020),s));float d=cd(p-o,s);float3 m=lerp(tn(hsl(H+16,.42,.46),hsl(H+60,.9,.985)),tn(hsl(H-4,.44,.30),hsl(H+30,.75,.90)),ss2(-.5*s,.17*s,p.y-o.y));m+=.10*ss2(.005,.001,-d);m*=.97+.06*ns(p*520);c=lerp(c,m,ss2(px,-px,d));}
float3 scene(float2 q){float2 p=q-float2(asp*.5,.5);if(h1(1)>.5)p.x=-p.x;float px=1/A.y;float3 c=lerp(tn(hsl(H-12,.60,.075),hsl(H-6,.78,.84)),tn(hsl(H+16,.54,.25),hsl(H+62,.92,.91)),ss2(-.5,.15,p.y));if(DK)c+=(stars(q,34)*1.1+stars(q+4,80)*.7)*ss2(.1,-.2,p.y);c*=.975+.05*ns(q*520);float2 sn=float2(asp*.20,-.20);float sd=length(p-sn);
for(int k=0;k<4;k++){float R=.235-k*.045,s=sd-R,s2=length(p-sn-float2(.006,.012))-R;c*=1-tn(.30,.12)*ss2(.026,-.012,s2)*step(0,s);c=lerp(c,tn(hsl(H+16-k*8,.46,.22+.21*k),hsl(H+44+k*11,.95,.86+.035*k))*(.975+.05*ns(q*520)),ss2(px,-px,s));}
nube(c,p,float2(-asp*.33,-.29),.19,1,px);nube(c,p,float2(-asp*.05,-.36),.12,2,px);
for(int i=0;i<7;i++){float t=i/6.0,b=.045+.076*i;if(i==1)nube(c,p,float2(asp*.33,-.075),.21,3,px);if(i==2)nube(c,p,float2(-asp*.19,-.045),.17,4,px);float d=capa(p,i,b),sh=capa(p-float2(-.010,-.016),i,b);
c*=1-tn(.52,.26)*ss2(i<4?-.045:-.012,.012,sh)*step(d,px)*(.6+.4*t);if(d<-px)continue;float3 k1=tn(hsl(H+44-62*t,.58,.43-.355*t),hsl(H+52-64*t,.82,.87-.36*t)),k2=tn(hsl(H+24-50*t,.62,.29-.245*t),hsl(H+34-56*t,.74,.78-.38*t));float3 m=lerp(k1,k2,saturate(d*4.2));float dd=p.y-(ed(p.x,i)+b);
if(i<3){float cap=p.y-b+.125-.018*i-.022*abs(frac(p.x*13+h1(i+8))*2-1)-.012*abs(frac(p.x*31)*2-1);m=lerp(m,tn(hsl(H+10,.40,.66-.10*i),hsl(H+58,.8,.975)),ss2(px*2,-px*2,cap)*.88);}
else if(i==3||i==5){float l=abs(frac(dd*30)-.5);m*=1+.09*ss2(.10,.03,l)*ss2(.30,.02,dd)*step(.01,dd);}else{float2 f=frac(rot(float2(p.x,dd),.785)*44)-.5;float s3=.27*ss2(.20,.01,dd)*step(0,dd);m=lerp(m,k1*1.16,ss2(s3+.05,s3-.05,length(f))*step(.02,s3)*.5);}
m+=tn(hsl(H+40,.6,.7)*.28,.30)*ss2(.0042,.0006,d);m*=.965+.07*ns(q*520);c=lerp(c,m,ss2(-px,px,d));}
return c;}",
// Horizonte: agujero negro con la luz doblada a su alrededor
@"
float3 sp(float3 d){float2 u=float2(atan2(d.z,d.x),asin(clamp(d.y,-1,1)));if(!DK){float n=fbm(u*2.3+5,6),m=fbm(u*4.1+17+n*2,6);float3 c=lerp(hsl(H-14,.72,.72),hsl(H+26,.85,.86),ss2(-.5,.5,u.y));c=lerp(c,hsl(H+66,.95,.92),ss2(.40,.78,n)*.9);c=lerp(c,hsl(H-46,.80,.80),ss2(.48,.85,m)*.6);return c+(stars(u,26)+stars(u+9,60)*.6)*.8;}float3 c=hsl(H-16,.7,.022);float n=fbm(u*2.3+5,6),m=fbm(u*4.1+17+n*2,6);c+=hsl(H+8,.80,.42)*ss2(.42,.90,n)*m*.75;c+=hsl(H+70,.80,.45)*ss2(.50,.92,m)*n*.42;c+=stars(u,26)*float3(1,.97,.94)*1.5+stars(u+9,60)*hsl(H,.6,.85)*.9;return c;}
float3 scene(float2 q){float2 p=q-float2(asp*(.5+.10*(h1(1)-.5)),.5);p.y=-p.y;p=rot(p,.24+.22*(h1(2)-.5));float inc=.155+.07*h1(3);float3 ro=float3(0,sin(inc),cos(inc))*15.5;float3 w=normalize(-ro),u=float3(1,0,0),v=cross(u,w);v=-v;v=normalize(cross(w,u));v*=sign(v.y);float3 d=normalize(p.x*u*1.18+p.y*v*1.18+w);
float bb=length(p);
float3 x=ro;float3 hv=cross(x,d);float hh=dot(hv,hv);float3 c=0;float al=0;bool in_=false;float mr=99;[loop]for(int s=0;s<230;s++){float r2=dot(x,x),r=sqrt(r2);mr=min(mr,r);if(r<1.02){in_=true;break;}if(r>24&&dot(x,d)>0)break;float st=clamp(r*.075,.035,.6)*(abs(x.y)<.5&&r<11?.75:1)*(1+1.3*ss2(.55,1,bb));float3 nx=x+d*st;d+=-1.5*hh*x/(r2*r2*r)*st;
if(x.y*nx.y<0){float k=x.y/(x.y-nx.y);float3 y=lerp(x,nx,k);float R=length(y);if(R>2.5&&R<9.6){float a=atan2(y.z,y.x);float om=T*2.1/pow(R,1.5);float l=log(R);float2 rp=float2(cos(a+om+l*2.2),sin(a+om+l*2.2));float n=fbm(rp*2.3+R*float2(1.9,.7),5),f=.5+.5*sin(R*15+n*9),g=fbm(float2(R*7.5,3),4);float den=ss2(2.5,3.3,R)*ss2(9.6,5.0,R)*(.30+1.15*n*g*2+.18*f);float dp=1+.62*dot(normalize(cross(float3(0,1,0),y)),normalize(-d))/sqrt(R*.42);float ht=pow(3.3/R,1.35);float3 k3=lerp(hsl(H-6,.92,.42),hsl(H+56,1,.70),ss2(.22,.72,ht*dp));k3=lerp(k3,hsl(H+76,1,.93),ss2(.72,1.45,ht*dp));float A1=saturate(den*1.15);c+=(1-al)*k3*A1*pow(max(dp,.05),2.6)*(.35+1.55*ht);al+=(1-al)*A1*.82;}}
x=nx;if(al>.985)break;}
float b=bb;if(!DK){c=1-exp(-c*1.9);return c+(1-al)*(in_?hsl(H-10,.65,.09):sp(normalize(d))*(1-.55*exp(-abs(b-.17)*16)));}if(!in_)c+=(1-al)*sp(normalize(d));c+=hsl(H+40,.95,.60)*.16*exp(-abs(b-.205)*13)+hsl(H+10,.9,.5)*.10*exp(-b*3.2);c=1-exp(-c*1.45);return c;}",
// Planeta: mundo con anillos, lunas, nebulosa y estrellas
@"
float3 neb(float2 q){float2 p=q*1.35+h1(1)*30;float2 w=float2(fbm(p+T*.004,5),fbm(p+9.2-T*.003,5));float a=fbm(p+w*2.1,7),b=fbm(p*1.7+w*1.6+20,7);if(!DK){float3 l=lerp(hsl(H-18,.76,.70),hsl(H+34,.90,.88),ss2(-.1,1.1,q.y+(a-.5)*.5));l=lerp(l,hsl(H+66,.98,.94),ss2(.40,.78,a)*.85);l=lerp(l,hsl(H-44,.85,.82),ss2(.48,.84,b)*.65);return l+(stars(q,30)+stars(q+5,64)*.7)*.75;}float3 c=hsl(H-20,.72,.030);c+=hsl(H-6,.82,.42)*pow(ss2(.30,.82,a),1.5)*.95;c+=hsl(H+58,.86,.55)*pow(ss2(.44,.86,b),1.7)*.95;c+=hsl(H-56,.80,.50)*pow(ss2(.50,.85,w.x*a*1.9),1.6)*.55;c*=.35+1.1*ss2(.25,.62,fbm(p*3.1+w*3,6));
c+=stars(q,30)*1.6+stars(q+5,64)*.9+stars(q+11,120)*.5;return c;}
float3 ringc(float r,out float a){float n=ns(float2(r*46,3))*.55+ns(float2(r*150,9))*.45;a=ss2(1.32,1.38,r)*ss2(2.38,2.24,r)*(.20+.95*n)*(1-.92*ss2(.022,.010,abs(r-1.93)))*(1-.6*ss2(.012,.004,abs(r-1.60)));return lerp(hsl(H+52,.62,.60),hsl(H+76,.80,.86),n);}
float3 scene(float2 q){float3 c=neb(q);float side=h1(4)>.5?1:-1;float2 ce=float2(asp*(.5+side*.13),.50+.04*(h1(5)-.5));float R=.255;float2 p=(q-ce)/R;p.y=-p.y;p=rot(p,.34*side);float3 L=normalize(float3(-.72*side,.42,.50));c+=hsl(H+26,.9,.55)*tn(.30,.10)*exp(-max(0,length(p)-1)*3.2);
float ti=.27;float rr=length(float2(p.x,p.y/ti));float a;float3 rc=ringc(rr,a);float r2=dot(p,p);float3 xr=float3(p.x,0,-p.y/ti);float sr=dot(xr,L);float3 pr=xr-L*sr;float shd=sr<0?ss2(.93,1.06,length(pr)):1;rc=tn(rc,lerp(rc,hsl(H+60,.95,.95),.45))*(tn(.10,.55)+tn(.95,.45)*shd);bool front=p.y<0;if(!front)c=lerp(c,rc,a*.94);
if(r2<1.02){float z=sqrt(max(0,1-r2));float3 N=float3(p,z);float ax=ti;float3 M=float3(N.x,N.y*cos(ax)-N.z*sin(ax)*0,N.z);float la=N.y*.96+N.z*.27;float lo=atan2(N.x,N.z*.96-N.y*.27)+T*.03;float tb=fbm(float2(lo*2.6,la*7)+h1(6)*20,6);float bd=la*6.2+(tb-.5)*1.25+.28*sin(lo*3+la*9);float s1=.5+.5*sin(bd*2.1),s2=ns(float2(bd*2.3,4));float3 b=lerp(hsl(H-6,.66,.30),hsl(H+18,.72,.56),s1);b=lerp(b,hsl(H+66,.80,.78),ss2(.45,.85,s2)*.75);b=lerp(b,hsl(H-34,.72,.36),ss2(.62,.95,ns(float2(bd*4.1,8)))*.55);
float2 sp=float2(lo*.55-.25*side,(la+.28)*1.5);float sd=length(sp);b=lerp(b,hsl(H+74,.90,.74)*(.80+.35*sin(sd*70+atan2(sp.y,sp.x)*2)),ss2(.19,.10,sd)*.85);
float df=dot(N,L);float3 rs=N-L*(N.y*.96+N.z*.27)/max(L.y,.05)*0;float t0=-(N.y*.963-N.z*.27)/(L.y*.963-L.z*.27);float rg=length(N+L*t0);float ra;ringc(rg,ra);float rsd=t0>0?1-ra*.62:1;float li=ss2(-.10,.85,df);if(DK)b*=.018+1.25*li*rsd;else b=lerp(b,1,.22)*lerp(hsl(H-10,.50,.52),1.08,li*rsd);b+=hsl(H-14,.85,tn(.62,.75))*pow(1-z,2.6)*(tn(.12,.35)+tn(1.25,.6)*ss2(-.25,.7,df));b+=hsl(H+66,.9,.85)*pow(saturate(dot(reflect(-L,N),float3(0,0,1))),14)*.13;c=lerp(c,b,ss2(1.0,.988,sqrt(r2)));}
if(front)c=lerp(c,rc,a*.94);
for(int i=0;i<2;i++){float an=T*.05*(1-i*.4)+h1(i+70)*6.28;float2 m=ce+float2(cos(an)*(.62+.16*i)*1.15,sin(an)*.20+(i==0?-.27:.29));float mr=i==0?.034:.018;float2 k=(q-m)/mr;k.y=-k.y;float d=dot(k,k);if(d<1.05){float3 N=float3(k,sqrt(max(0,1-d)));float cr=fbm(k*2.6+i*9,5);float3 b=lerp(hsl(H-10,.30,.36),hsl(H+50,.42,.76),ss2(.3,.7,cr))*(tn(.03,.45)+tn(1.15,.75)*ss2(-.05,.8,dot(N,L)));b+=hsl(H-14,.7,.6)*pow(1-N.z,3)*.4*ss2(-.2,.5,dot(N,L));c=lerp(c,b,ss2(1,.95,sqrt(d)));}}
return c;}"
    };
}
