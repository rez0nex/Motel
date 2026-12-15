using UnityEngine;
using static UnityEngine.Mathf;
using static Motel.Editor.MotelReceptionArt;
using B = Motel.Editor.MotelReceptionArt.Batch;
using Device = Motel.ReceptionDeskControl.Device;

namespace Motel.Editor
{
    public static partial class MotelReceptionSceneSetup
    {
        static void BuildDigits(Transform display, Transform bezel)
        {
            display.GetComponent<MeshRenderer>().enabled=false;
            if(!display.TryGetComponent(out SevenSegmentClock clock))
                clock=display.gameObject.AddComponent<SevenSegmentClock>();
            // A B C D E F G, clockwise from the top, then the centre bar.
            int[] codes={0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d,0x07,0x7f,0x6f};
            var digits=new Mesh[10];
            for(int i=0;i<digits.Length;++i)
            {
                var b=new B();
                void Segment(int bit,float x,float y,float angle)
                {
                    if((codes[i]&(1<<bit))==0)return;
                    b.At(V(x,y,0),Q(0,0,angle),()=>{
                        b.Grid("Digit",4,1,(u,v)=>{
                            float tip=Abs(u-.5f)*2;
                            return V((u-.5f)*.021f,(.5f-v)*(tip>.9f?.0004f:.0046f),0);
                        });
                    });
                }
                Segment(0,0,.024f,0); Segment(1,.012f,.012f,90); Segment(2,.012f,-.012f,90);
                Segment(3,0,-.024f,0);Segment(4,-.012f,-.012f,90);Segment(5,-.012f,.012f,90);
                Segment(6,0,0,0);
                var temp=b.Save(bezel,"Clock glyph "+i);
                digits[i]=temp.GetComponent<MeshFilter>().sharedMesh;
                Remove(temp);
            }
            var slots=new MeshFilter[6];
            for(int i=0;i<6;i++)
            {
                var node=Node(bezel,"Digit "+i,V((i/2-1)*.080f+(i%2==0?-.0175f:.0175f),0,.0036f));
                slots[i]=node.gameObject.AddComponent<MeshFilter>();
                var renderer=node.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=Material("Digit");
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            clock.Configure(slots,digits);
        }

        static void PowerSymbol(B b,Vector3 position,float radius)
        {
            var curve=new Vector3[21];
            for(int i=0;i<curve.Length;i++)
            {
                float a=Lerp(.53f,2*PI-.53f,i/20f);
                curve[i]=position+V(Sin(a),Cos(a),0)*radius;
            }
            b.Wire("Ivory",.0011f,curve);
            b.Line("Ivory",.00115f,position+Vector3.up*radius*1.3f,position);
        }

        static void ComputerPower(Transform pc,Renderer display)
        {
            var b=new B();
            b.B("Ink",0,0,0,.055f,.044f,.009f,.004f);
            var socket=b.Save(pc,"Power socket",V(.155f,.102f,-.2115f));
            socket.localScale=Vector3.one*.5f;
            b=new B();
            b.B("PlasticEdge",0,0,0,.048f,.036f,.014f,.004f);
            PowerSymbol(b,V(0,0,-.0077f),.0105f);
            var button=b.Save(socket,"Computer power",V(0,0,-.008f));
            Solid(button,Vector3.zero,V(.091f,.074f,.041f));
            b=new B();b.Orb("LED",Vector3.zero,.012f,.009f,.007f);
            var led=b.Save(pc,"Monitor LED",V(.11f,.103f,-.212f)).GetComponent<Renderer>();
            b=new B();b.Orb("LED",Vector3.zero,.009f,.009f,.005f);
            var towerLED=V(.768f,.261f,-.485f);
            b.At(V(.889f,Work,-.456f)-towerLED,Q(0,9),()=>b.B("LED",.167f,.029f,.061f,.008f,.002f,.004f,0));
            var tower=b.Save(pc.parent,"Tower LED",towerLED).GetComponent<Renderer>();
            button.gameObject.AddComponent<ReceptionDeskControl>().Configure(Device.Computer,button,
                bulb:led,unlit:Material("UnlitLed"),crt:display,secondary:tower);
        }

        static void LampPower(Transform lamp,Vector3 head,Quaternion tilt,B lining)
        {
            var b=new B();
            b.At(head,tilt,()=>
                b.Orb("Tube",V(0,-.096f,0),.067f,.092f,.067f));
            var bulb=b.Save(lamp,"Pearl bulb").GetComponent<Renderer>();
            var reflector=lining.Save(lamp,"Enamel reflector",head).GetComponent<Renderer>();
            reflector.transform.localRotation=tilt;
            bulb.shadowCastingMode=reflector.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            // Keep the source inside the dome. Aim beyond the centre fold to compensate for the
            // faster falloff on the far page. Only the small working area needs a shadow map.
            var source=head+tilt*V(0,-.116f,0);
            var spot=Bulb(lamp,source,.46f,1.22f,new Color(1,.78f,.51f),true);
            spot.type=LightType.Spot;spot.spotAngle=102;spot.innerSpotAngle=23;
            spot.shadowNearPlane=.025f;spot.shadowBias=.012f;spot.shadowNormalBias=.08f;
            spot.transform.localRotation=Quaternion.LookRotation(V(.819f,.05f,-.101f)-source);
            b=new B();
            b.B("DarkMetal",0,0,0,.056f,.015f,.047f,.006f);
            b.B("Ink",0,.008f,0,.048f,.004f,.041f);
            // The socket sets the azimuth. The rocker can still pivot on its own local X axis.
            var facing=Vector3.ProjectOnPlane(tilt*Vector3.down,Vector3.up).normalized;
            var socket=b.Save(lamp,"Lamp switch socket",facing*.058f+Vector3.up*.0235f);
            socket.localRotation=Quaternion.LookRotation(-facing);
            socket.localScale=Vector3.one*.5f;
            b=new B();
            b.B("PlasticEdge",0,0,0,.041f,.011f,.034f,.003f);
            b.B("Shade",0,.0055f,.007f,.002f,.0009f,.007f);
            b.Hoop("Shade",V(0,.0055f,-.007f),.0035f,.0006f,true,12);
            var button=b.Save(socket,"Lamp rocker",V(0,.013f,0));
            button.localRotation=Q(13);
            Solid(button,Vector3.zero,V(.092f,.056f,.081f));
            button.gameObject.AddComponent<ReceptionDeskControl>().Configure(Device.Lamp,button,
                spot:spot,bulb:bulb,unlit:Material("Ivory"),secondary:reflector);
        }

        static void FanPower(Transform fan,Transform blades)
        {
            var b=new B();
            b.B("Ink",0,0,0,.062f,.016f,.038f);
            var socket=b.Save(fan,"Fan switch socket",V(.008f,.042f,-.081f));
            socket.localScale=Vector3.one*.5f;
            b=new B();
            b.B("RedBinder",0,0,0,.055f,.017f,.032f,.004f);
            b.At(V(0,.009f,0),Q(90),()=>PowerSymbol(b,Vector3.zero,.009f));
            var button=b.Save(socket,"Fan switch",V(0,.013f,0));
            Solid(button,Vector3.zero,V(.119f,.059f,.079f));
            button.gameObject.AddComponent<ReceptionDeskControl>().Configure(Device.Fan,button,rotor:blades);
        }
    }
}
