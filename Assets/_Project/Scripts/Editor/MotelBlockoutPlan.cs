using System;
using System.Collections.Generic;
using System.Linq;

namespace Motel.Editor
{
    public sealed class MotelBlockoutPlan
    {
        public const float Height = 2.8f, WallThickness = 0.16f, DoorWidth = 1.5f, DoorHeight = 2.3f;
        public const float CorridorWidth = 2.4f, GuestStart = 6, RoomPitch = 5.16f, WingEnd = GuestStart + 4 * RoomPitch;
        public const float ResidentialZ = 9.12f, ServicePitch = 6.24f, TechnicalCenterZ = -7.68f, LinenCenterZ = -1.44f, OfficeCenterZ = 4.8f;
        public const float OuterZ = 1.2f + 6.5f + WallThickness;
        public readonly List<Box> Boxes = new List<Box>();
        public readonly List<Door> Doors = new List<Door>();
        public readonly List<Sign> Signs = new List<Sign>();
        public readonly List<Zone> Zones = new List<Zone>();
        public readonly List<MotelGuestRoomModule.Layout> Rooms = new List<MotelGuestRoomModule.Layout>();
        public readonly List<Window> Windows = new List<Window>();
        public const float HallWest = -1.6f, HallSouth = -18.6f, DeskX = 2.26f;
        public readonly float SpawnX = DeskX - 1.29f, SpawnZ = -13.6f, SpawnYaw = 90;

        public sealed class Box
        {
            public string Name, Group, Material;
            public float X, Y, Z, Width, Height, Depth;
            public bool Solid;
        }
        public sealed class Door
        {
            public string Name, From, To;
            public float X, Z, Yaw, Width = DoorWidth, OpenAngle = -95;
            public float HingeInset, HingeNormalOffset, PanelNormalOffset, Thickness = .12f;
            public float EdgeGap = .01f;
            public float PanelWidth => Width - 2 * (EdgeGap + HingeInset);
            public bool Operable;
        }
        public sealed class Sign
        {
            public string Id, Text;
            public float X, Y, Z, Yaw;
        }
        public sealed class Zone
        {
            public string Id;
            public float MinX, MaxX, MinZ, MaxZ, TargetX, TargetZ;
            public bool Reachable;
        }
        public sealed class Opening
        {
            public float Center, Width;
            public Opening(float center, float width) { Center = center; Width = width; }
        }
        public sealed class Window
        {
            public string Name;
            public float X, Z, Width;
            public bool AlongZ;
            public float SillHeight = Sill, TopHeight = Top;
            public const float Sill = 1.1f, Top = 2.2f;
        }

        public static MotelBlockoutPlan Create()
        {
            var p = new MotelBlockoutPlan();
            p.Shell(); p.GuestRooms(); p.ServiceWing(); p.Outside();
            return p;
        }

        private void Shell()
        {
            float r=ResidentialZ;
            Add("Ground","Outside","Ground",14,-.17f,-7+r/2,44,.26f,44+r);
            Add("Residential Floor","Floors","Floor",(GuestStart+WingEnd)/2,-.1f,r,WingEnd-GuestStart+.16f,.2f,OuterZ*2+.16f);
            Add("Corridor Turn Floor","Floors","Floor",4.8f,-.1f,r,2.4f,.2f,2.56f);
            Add("Reception Floor","Floors","Floor",(HallWest+6)/2,-.1f,(HallSouth-10.8f)/2,6.16f-HallWest,.2f,-10.64f-HallSouth);
            Add("Service Passage Floor","Floors","Floor",4.8f,-.1f,-1.44f,2.56f,.2f,18.88f);
            float roomDepth=OuterZ-1.2f;
            foreach(int direction in new[]{1,-1})Add(direction>0?"North Ceiling":"South Ceiling","Ceilings","Ceiling",(GuestStart+WingEnd)/2,2.9f,r+direction*(OuterZ+1.2f)/2,WingEnd-GuestStart+.16f,.2f,roomDepth);
            Add("Corridor Ceiling","Ceilings","Ceiling",(3.6f+WingEnd)/2,2.9f,r,WingEnd-3.6f,.2f,2.4f);
            Add("Reception Ceiling","Ceilings","Ceiling",(HallWest+6)/2,2.9f,(HallSouth-10.8f)/2,6.16f-HallWest,.2f,-10.64f-HallSouth);
            Add("Service Passage Ceiling","Ceilings","Ceiling",4.8f,2.9f,-1.44f,2.56f,.2f,18.72f);
            foreach(var service in new[]{new {Name="Technical",Z=TechnicalCenterZ},new {Name="Linen",Z=LinenCenterZ},new {Name="Office",Z=OfficeCenterZ}})
            {
                Add(service.Name+" Floor","Floors","Floor",.08f,-.1f,service.Z,7.04f,.2f,6.24f);
                Add(service.Name+" Ceiling","Ceilings","Ceiling",.08f,2.9f,service.Z,7.04f,.2f,6.24f);
            }
            float[] windows=Enumerable.Range(0,4).Select(i=>GuestStart+i*RoomPitch+.08f+1.6f).ToArray();
            WallWithWindows("North Exterior",GuestStart,WingEnd,r+OuterZ,windows);
            WallWithWindows("South Exterior",GuestStart,WingEnd,r-OuterZ,windows);
            WallWithWindows("Reception Back",HallWest,6,HallSouth,new[]{4.15f});
            WallZ("Reception West",HallWest,HallSouth,-10.8f);
            WallZ("Corridor West",3.6f,r-1.2f,r+1.2f);WallX("Corridor Turn North",3.6f,GuestStart,r+1.2f);
            WallZ("North West Exterior",GuestStart,r+1.2f,r+OuterZ);
            WallZ("East Exterior",WingEnd,r-OuterZ,r+OuterZ,r);
            // Preserve the corridor wall and the existing entrance header/hinge; split only the hall part for glazing.
            WallZ("Service East",6,HallSouth,r-1.2f,-13.6f);
            var lower=Boxes.Single(b=>b.Name=="Service East Segment 0");lower.Z=(HallSouth-16.05f)/2;lower.Depth=-16.05f-HallSouth;
            var upper=Boxes.Single(b=>b.Name=="Service East Segment 1");upper.Z=(-11.15f+r-1.2f)/2;upper.Depth=r-1.2f+11.15f;
            WallZ("Reception Entry South Pier",6,-14.95f,-14.35f);
            WallZ("Reception Entry North Pier",6,-12.85f,-12.25f);
            for(int index=0;index<2;index++)
            {
                float z=index==0?-15.5f:-11.7f;const float width=1.1f,sill=1.1f,top=2.3f;
                string n="Reception Entry Window "+index;
                Windows.Add(new Window{Name=n,X=6,Z=z,Width=width,AlongZ=true,SillHeight=sill,TopHeight=top});
                Add(n+" Sill Wall","Walls","Wall",6,sill/2,z,.16f,sill,width);
                Add(n+" Header Wall","Walls","Wall",6,(top+Height)/2,z,.16f,Height-top,width);
                Add(n+" Glass","Windows","Glass",6,(sill+top)/2,z,.009f,top-sill-.06f,width-.06f);
                foreach(int side in new[]{-1,1})
                {
                    Add(n+" Vertical "+side,"Windows","Equipment",6,(sill+top)/2,z+side*(width-.055f)/2,.18f,top-sill,.055f);
                    Add(n+" Horizontal "+side,"Windows","Equipment",6,(sill+top)/2+side*(top-sill-.055f)/2,z,.18f,.055f,width);
                }
            }
            DoorAt("Emergency Exit","L03","L05",WingEnd,r,90,true,"Запасной выход");
            DoorAt("Main Entrance","L02","L01",6,-13.6f,90,true,null);
            var entry=Doors.Last(); entry.HingeInset=.04f; entry.EdgeGap=.0035f; entry.HingeNormalOffset=.09f; entry.PanelNormalOffset=-.045f; entry.Thickness=.082f;
            ZoneAt("L03",3.6f,WingEnd,r-1.2f,r+1.2f,13,r);
            ZoneAt("L13",3.6f,6,-10.8f,r-1.2f,4.8f,-1.44f);
            ZoneAt("L02",HallWest,6,HallSouth,-10.8f,4.8f,-12);
        }

        private void GuestRooms()
        {
            for (int i = 0; i < 4; i++)
            {
                float left = GuestStart + i * RoomPitch;
                MotelGuestRoomModule.Build(this, i + 1, left, ResidentialZ+1.2f, 1, i == 1 || i == 3);
                MotelGuestRoomModule.Build(this, i + 5, left, ResidentialZ-1.2f, -1, i >= 2);
                if (i == 0) continue;
                WallZ("North Divider " + i, left, ResidentialZ+1.2f, ResidentialZ+OuterZ);
                if (i == 3)
                {
                    var seven = Rooms.Single(r => r.Number == 7);
                    float connectionZ = seven.Z(MotelGuestRoomModule.ConnectionDepth);
                    WallWithOpenings("Divider 7-8", ResidentialZ-OuterZ, ResidentialZ-1.2f, left, true, new Opening(connectionZ, 1.2f));
                    // Park the leaf north of the passage, inside 7; the old swing cut Lera's first step in 8.
                    DoorAt("Connection 7-8", "Room7.Living", "Room8.Living", left, connectionZ, 90, true, "7 ↔ 8", 1.2f, 95);
                }
                else WallZ("South Divider " + i, left, ResidentialZ-OuterZ, ResidentialZ-1.2f);
            }
        }

        private void ServiceWing()
        {
            WallX("Office North",-3.44f,3.6f,7.92f);
            WallX("Office Linen Divider",-3.44f,3.6f,1.68f);
            WallX("Linen Technical Divider",-3.44f,3.6f,-4.56f);
            WallX("Technical Reception Divider",-3.44f,3.6f,-10.8f);
            WallZ("Service Doors Wall",3.6f,-10.8f,7.92f,TechnicalCenterZ,LinenCenterZ,OfficeCenterZ);
            DoorAt("Office","L13","L04",3.6f,OfficeCenterZ,-90,true,"Кабинет");
            DoorAt("Linen","L13","L11",3.6f,LinenCenterZ,-90,true,"Бельевая",DoorWidth,-95);
            DoorAt("Technical","L13","L06",3.6f,TechnicalCenterZ,-90,true,"Техническая",DoorWidth,-95);
            foreach (var door in Doors.Where(d => d.Name == "Office" || d.Name == "Linen" || d.Name == "Technical"))
            {
                door.HingeInset = .045f; door.HingeNormalOffset = .105f;
                door.PanelNormalOffset = -.045f; door.Thickness = .08f;
                foreach (int side in new[] { -1, 1 })
                    Add(door.Name + " Frame Jamb " + side, "Service Door Frames", "Furniture", 3.6f, 1.15f,
                        door.Z + side * (door.Width / 2 - .0225f), .24f, 2.30f, .045f);
                Add(door.Name + " Frame Header", "Service Door Frames", "Furniture", 3.6f, 2.285f, door.Z, .24f, .03f, door.Width);
            }
            ZoneAt("L04",-3.36f,3.52f,1.76f,7.84f,1.7f,OfficeCenterZ);
            ZoneAt("L11",-3.36f,3.52f,-4.48f,1.60f,.08f,LinenCenterZ);
            ZoneAt("L06",-3.36f,3.52f,-10.72f,-4.64f,.08f,TechnicalCenterZ);
            // A high frosted aperture in the OUTER west wall of the linen room.
            const float wz=-3.06f, ww=1.25f, sill=1.85f, top=2.45f;
            WallZ("Service West Lower",-3.44f,-10.8f,wz-ww/2);
            WallZ("Service West Upper",-3.44f,wz+ww/2,1.68f);
            Add("Linen Window Sill Wall","Walls","Wall",-3.44f,sill/2,wz,.16f,sill,ww);
            Add("Linen Window Header Wall","Walls","Wall",-3.44f,(top+Height)/2,wz,.16f,Height-top,ww);
            const string name="Linen Exterior Window 0";
            Windows.Add(new Window{Name=name,X=-3.44f,Z=wz,Width=ww,AlongZ=true,SillHeight=sill,TopHeight=top});
            Add(name+" Glass","Windows","Glass",-3.44f,(sill+top)/2,wz,.035f,top-sill-.06f,ww-.06f);
            foreach(int side in new[]{-1,1})
            {
                Add(name+" Vertical "+side,"Windows","Equipment",-3.44f,(sill+top)/2,wz+side*(ww-.055f)/2,.18f,top-sill,.055f);
                Add(name+" Horizontal "+side,"Windows","Equipment",-3.44f,(sill+top)/2+side*(top-sill-.055f)/2,wz,.18f,.055f,ww);
            }
            const float ow=2.10f, os=1.16f, ot=2.42f;
            WallZ("Office Outer South",-3.44f,1.68f,OfficeCenterZ-ow/2);
            WallZ("Office Outer North",-3.44f,OfficeCenterZ+ow/2,7.92f);
            Add("Office Window Sill Wall","Walls","Wall",-3.44f,os/2,OfficeCenterZ,.16f,os,ow);
            Add("Office Window Header Wall","Walls","Wall",-3.44f,(ot+Height)/2,OfficeCenterZ,.16f,Height-ot,ow);
            const string officeWindow="Office Exterior Window 0";
            Windows.Add(new Window{Name=officeWindow,X=-3.44f,Z=OfficeCenterZ,Width=ow,AlongZ=true,SillHeight=os,TopHeight=ot});
            Add(officeWindow+" Glass","Windows","Glass",-3.44f,(os+ot)/2,OfficeCenterZ,.035f,ot-os-.06f,ow-.06f);
            foreach(int side in new[]{-1,1})
            {
                Add(officeWindow+" Vertical "+side,"Windows","Equipment",-3.44f,(os+ot)/2,OfficeCenterZ+side*(ow-.055f)/2,.18f,ot-os,.055f);
                Add(officeWindow+" Horizontal "+side,"Windows","Equipment",-3.44f,(os+ot)/2+side*(ot-os-.055f)/2,OfficeCenterZ,.18f,.055f,ow);
            }
        }

        private void Outside()
        {
            Add("Parking Surface", "Outside", "Asphalt", 16.5f, -0.025f, -15.5f, 19, 0.03f, 10, false);
            Add("Road", "Outside", "Asphalt", 15, -0.025f, -23, 36, 0.03f, 4, false);
            Add("Emergency Walkway", "Outside", "Paving", WingEnd + 1.7f, -0.025f, -8.7f+ResidentialZ/2, 3.2f, 0.03f, 19.4f+ResidentialZ, false);
            Add("Courtyard Extension","Outside","Paving",16.5f,-.025f,-4.66f,19,.03f,11.68f,false);
            Add("Main Walkway", "Outside", "Paving", 7.1f, -0.025f, -13.6f, 2.2f, 0.03f, 3, false);
            for (int i = 0; i <= 4; i++)
                Add("Parking Stripe " + i, "Outside", "Paint", 8.5f + i * 4, 0.002f, -13.6f, 0.08f, 0.012f, 5, false);
            Add("Parking Back Stripe", "Outside", "Paint", 16.5f, 0.002f, -11.1f, 16, 0.012f, 0.08f, false);
            Add("Assembly Marker", "Outside", "Marker", 18, 0.005f, -18.1f, 3, 0.02f, 2, false);
            Add("Assembly Sign Post", "Outside", "Equipment", 19.9f, 1, -18.8f, 0.08f, 2, 0.08f);
            ZoneAt("L01", 7, 26, -20.5f, -10.5f, 18, -18.1f);
            ZoneAt("L05", WingEnd + 0.1f, WingEnd + 3.4f, -19, ResidentialZ+1.2f, WingEnd + 2, ResidentialZ);
            ZoneAt("L12", -3, 33, -25, -21, 18, -23);
        }

        private void WallWithWindows(string name, float start, float end, float z, float[] centers)
        {
            const float width = 1.6f, rim = 0.055f;
            float cursor = start;
            for (int i = 0; i < centers.Length; i++)
            {
                float x = centers[i], left = x - width / 2, right = x + width / 2;
                WallBox(name + " Segment " + i, (cursor + left) / 2, z, left - cursor, Height / 2, Height, false);
                WallBox(name + " Sill " + i, x, z, width, Window.Sill / 2, Window.Sill, false);
                WallBox(name + " Lintel " + i, x, z, width, (Window.Top + Height) / 2, Height - Window.Top, false);
                string id = name + " Window " + i;
                Windows.Add(new Window { Name = id, X = x, Z = z, Width = width });
                Add(id + " Glass", "Windows", "Glass", x, (Window.Sill + Window.Top) / 2, z,
                    width - rim * 2, Window.Top - Window.Sill - rim * 2, name == "Reception Back" ? .009f : .035f);
                foreach (int side in new[] { -1, 1 })
                {
                    Add(id + " Vertical " + side, "Windows", "Equipment", x + side * (width - rim) / 2,
                        (Window.Sill + Window.Top) / 2, z, rim, Window.Top - Window.Sill, 0.18f);
                    Add(id + " Horizontal " + side, "Windows", "Equipment", x,
                        (Window.Sill + Window.Top) / 2 + side * (Window.Top - Window.Sill - rim) / 2,
                        z, width, rim, 0.18f);
                }
                Add(id + " Mullion", "Windows", "Equipment", x, (Window.Sill + Window.Top) / 2,
                    z, rim, Window.Top - Window.Sill, 0.12f);
                cursor = right;
            }
            WallBox(name + " Segment " + centers.Length, (cursor + end) / 2, z, end - cursor, Height / 2, Height, false);
        }

        internal void WallX(string name, float start, float end, float z, params float[] openings)
            => WallWithOpenings(name, start, end, z, false, openings.Select(c => new Opening(c, DoorWidth)).ToArray());
        internal void WallZ(string name, float x, float start, float end, params float[] openings)
            => WallWithOpenings(name, start, end, x, true, openings.Select(c => new Opening(c, DoorWidth)).ToArray());

        internal void WallWithOpenings(string name, float start, float end, float fixedAxis, bool alongZ, params Opening[] openings)
        {
            Array.Sort(openings, (a,b) => a.Center.CompareTo(b.Center));
            float cursor = start;
            for (int i = 0; i <= openings.Length; i++)
            {
                float stop = i < openings.Length ? openings[i].Center - openings[i].Width / 2 : end;
                if (stop < cursor - 0.001f) throw new InvalidOperationException("Overlapping wall openings: " + name);
                if (stop > cursor) WallBox(name + " Segment " + i, (cursor + stop) / 2, fixedAxis, stop - cursor, Height / 2, Height, alongZ);
                if (i < openings.Length)
                {
                    WallBox(name + " Header " + i, openings[i].Center, fixedAxis, openings[i].Width,
                        (Height + DoorHeight) / 2, Height - DoorHeight, alongZ);
                    cursor = openings[i].Center + openings[i].Width / 2;
                }
            }
        }

        private void WallBox(string name, float center, float fixedAxis, float length, float y, float height, bool alongZ)
            => Add(name, "Walls", "Wall", alongZ ? fixedAxis : center, y, alongZ ? center : fixedAxis,
                alongZ ? WallThickness : length, height, alongZ ? length : WallThickness);

        internal void DoorAt(string name, string from, string to, float x, float z, float yaw, bool operable, string label,
            float width = DoorWidth, float angle = -95, float labelYaw = float.NaN)
        {
            Doors.Add(new Door { Name = name, From = from, To = to, X = x, Z = z, Yaw = yaw, Operable = operable, Width = width, OpenAngle = angle });
            if (label == null) return;
            if (float.IsNaN(labelYaw)) labelYaw = yaw;
            double r = labelYaw * Math.PI / 180;
            Signs.Add(new Sign { Id = name, Text = label, X = x - (float)Math.Sin(r) * 0.12f,
                Y = 2.46f, Z = z - (float)Math.Cos(r) * 0.12f, Yaw = labelYaw });
        }

        internal void ZoneAt(string id, float minX, float maxX, float minZ, float maxZ, float x, float z, bool reachable = true)
            => Zones.Add(new Zone { Id = id, MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, TargetX = x, TargetZ = z, Reachable = reachable });

        internal void Add(string name, string group, string material, float x, float y, float z, float width, float height, float depth, bool solid = true)
            => Boxes.Add(new Box { Name = name, Group = group, Material = material, X = x, Y = y, Z = z, Width = width, Height = height, Depth = depth, Solid = solid });
    }
}
