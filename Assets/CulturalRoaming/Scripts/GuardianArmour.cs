using System.Collections.Generic;
using UnityEngine;

namespace CulturalRoaming
{
    // Independently sculpted monk, following the original choreography in one draw call.
    internal sealed class GuardianArmour
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> surfaceCoordinates = new List<Vector3>();
        readonly List<Color32> metals = new List<Color32>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<int> indices = new List<int>();
        readonly List<Transform> frames = new List<Transform>();
        readonly List<(Transform frame, Transform from, Transform to)> segments =
            new List<(Transform, Transform, Transform)>();
        readonly List<(Transform frame, Transform hip, Transform knee, Transform ankle, float height)> trouserRings =
            new List<(Transform, Transform, Transform, Transform, float)>();
        const float TrouserReferenceLength = .44f;
        readonly Transform root, torso, hips, mask, chest, neck, head, pelvis, shoulderL, shoulderR;
        readonly Transform[] palms = new Transform[2], wrists = new Transform[2], fingers = new Transform[2];
        readonly Transform[] shoes=new Transform[2], feet=new Transform[2], toes=new Transform[2];
        readonly Mesh mesh;
        readonly GameObject rig;
        const byte Patina = 0, Bronze = 50, DarkBronze = 76, Eye = 96, Robe = 120,
            Collar = 146, Wrap = 173, Sash = 197, Thread = 222;

        public GuardianArmour(Transform owner, IReadOnlyDictionary<string, Transform> bones, SkinnedMeshRenderer skin)
        {
            root = owner;
            rig = new GameObject("Guardian articulation");
            rig.transform.SetParent(owner.parent, true);
            chest = bones["Bip01 Spine1"];
            neck = bones["Bip01 Neck"];
            head = bones["Bip01 Head"];
            pelvis = bones["Bip01 Pelvis"];
            shoulderL = bones["Bip01 L UpperArm"];
            shoulderR = bones["Bip01 R UpperArm"];
            torso = Frame("Wrap tunic");
            TailorTunic();
            hips = Frame("Waist and tunic hem");
            TailorWaist();
            mask = Frame("Sculpted head");
            SculptHead();

            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                string prefix = i == 0 ? "Bip01 L " : "Bip01 R ";
                Transform Bone(string part) => bones[prefix + part];

                Segment(Bone("UpperArm"), Bone("Forearm"));
                Cloth(Vector3.zero, .98f, Bronze, .004f, (.72f,.096f),(.93f,.087f),(1.12f,.077f));
                Cloth(Vector3.zero, .96f, Robe, .014f,
                    (-.34f,.022f),(-.24f,.10f),(-.05f,.141f),(.24f,.15f),(.55f,.148f),(.78f,.14f),(.85f,.144f),(.89f,.124f),(.86f,.091f));
                Cloth(Vector3.zero, .97f, Collar, .01f, (.79f,.139f),(.84f,.145f),(.882f,.137f));

                Segment(Bone("Forearm"), Bone("Hand"));
                Cloth(Vector3.zero, .9f, Bronze, .005f,
                    (-.26f,.04f),(-.16f,.071f),(.05f,.093f),(.26f,.087f),(.68f,.067f),(.98f,.056f),(1.06f,.048f));
                Bandages(.84f, .38f, 6, .072f, .054f, Collar);

                TailorTrousers(Bone("Thigh"), Bone("Calf"), Bone("Foot"));
                Segment(Bone("Calf"), Bone("Foot"));
                Cloth(Vector3.zero, .93f, Wrap, .006f, (.28f,.098f),(.42f,.101f),(.65f,.083f),(.92f,.071f),(1.13f,.068f));
                Bandages(.90f, .32f, 10, .109f, .073f, Wrap);

                shoes[i] = Frame(prefix + "cloth shoe");
                feet[i] = Bone("Foot");
                toes[i] = Bone("Toe0");
                var shoeCentre = new Vector3(0, 0, .074f);
                Turn(shoeCentre, 1.96f, Sash, (-.095f,.005f),(-.093f,.095f),(-.066f,.103f),(-.03f,.101f),(.013f,.088f),(.047f,.069f),(.065f,.002f));
                Turn(shoeCentre, 1.97f, Collar, (-.09f,.095f),(-.082f,.10f),(-.071f,.102f));

                wrists[i] = Bone("Hand");
                fingers[i] = Bone("Finger1");
                palms[i] = Frame(prefix + "palm");
                Turn(Vector3.zero,.63f,Bronze,(-.027f,.041f),(.03f,.065f),(.083f,.07f),(.113f,.062f),(.125f,.018f),(.132f,.001f));
                for (int finger = 0; finger < 4; finger++)
                {
                    float length = (.093f - Mathf.Abs(finger - 1) * .014f) * (i == 0 ? 1 : .53f);
                    var fingerBase = new Vector3((finger - 1.5f) * .031f, .10f - .005f * Mathf.Abs(finger - 1), 0);
                    Ellipsoid(fingerBase + Vector3.up * length * .45f, new Vector3(.016f, length * .64f, .017f), Bronze, 12);
                }
                Ellipsoid(new Vector3(-side*.059f,.053f,.02f),new Vector3(.024f,.05f,.026f),Bronze, 14);
            }

            mesh = new Mesh { name="Bronze Guardian | sculpted monk", indexFormat =
                vertices.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetColors(metals);
            mesh.SetUVs(0, surfaceCoordinates);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            var bind = new Matrix4x4[frames.Count];
            for(int i=0;i<bind.Length;i++) bind[i]=Matrix4x4.identity;
            mesh.bindposes = bind;
            mesh.boneWeights = weights.ToArray();
            skin.bones = frames.ToArray();
            skin.rootBone = owner;
            skin.sharedMesh = mesh;
            skin.localBounds = new Bounds(Vector3.up, Vector3.one*5);
            vertices.Clear(); surfaceCoordinates.Clear(); metals.Clear(); indices.Clear(); weights.Clear();
            Follow(0);
        }

        Transform Frame(string name)
        {
            var frame = new GameObject(name).transform;
            frame.SetParent(rig.transform,false);
            frames.Add(frame);
            return frame;
        }

        void Segment(Transform start, Transform end)
        {
            var frame = Frame(start.name + " clothing");
            segments.Add((frame, start, end));
        }

        void TailorTunic()
        {
            Cloth(Vector3.zero, .77f, Robe, .012f,
                (-.40f,.16f),(-.35f,.239f),(-.22f,.255f),(-.10f,.274f),(.02f,.295f),(.13f,.311f),
                (.21f,.278f),(.28f,.166f),(.29f,.119f));
            Turn(Vector3.zero, .88f, Bronze, (.24f,.119f),(.29f,.109f),(.37f,.092f));

            // The narrow underlap crosses behind the main diagonal facing.
            Neckline(.46f, -.72f, .255f, -.04f, .047f);
            Neckline(-.51f, 1.18f, .267f, -.31f, .058f);

            // A short strand hangs above the diagonal seam.
            for (int i = -6; i <= 6; i++)
            {
                float t = i / 6f;
                var centre = new Vector3(t * .154f, .139f + .143f * t * t, .253f - .11f * t * t);
                Ellipsoid(centre, Vector3.one * (i == 0 ? .023f : .0155f), i == 0 ? Thread : Patina, 10);
            }
        }

        void Neckline(float fromAngle, float toAngle, float fromHeight, float toHeight, float width)
        {
            const int count = 30;
            int start = vertices.Count;
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                float angle = Mathf.Lerp(fromAngle, toAngle, t);
                float height = Mathf.Lerp(fromHeight, toHeight, t) - Mathf.Sin(Mathf.PI * t) * .034f;
                for (int j = 0; j < 4; j++)
                {
                    float y = height + (j / 3f - .5f) * width;
                    float radius = TunicRadius(y) + (j == 0 || j == 3 ? .012f : .018f);
                    Point(new Vector3(Mathf.Sin(angle)*radius,y,Mathf.Cos(angle)*radius*.77f),j == 0 ? Collar : Wrap);
                    if (i == 0 || j == 0) continue;
                    int n = start + 4*i + j;
                    if (toAngle>fromAngle) Quad(n-5,n-1,n,n-4);
                    else Quad(n-5,n-4,n,n-1);
                }
            }
        }

        static float TunicRadius(float y)
        {
            if (y > .21f) return Mathf.Lerp(.278f,.136f,Mathf.InverseLerp(.21f,.29f,y));
            if (y > .13f) return Mathf.Lerp(.311f,.278f,Mathf.InverseLerp(.13f,.21f,y));
            return Mathf.Lerp(.244f,.311f,Mathf.InverseLerp(-.315f,.13f,y));
        }

        void TailorWaist()
        {
            Cloth(Vector3.zero, .81f, Robe, .023f, (-.285f,.319f),(-.249f,.331f),(-.17f,.307f),
                (-.07f,.293f),(.06f,.263f),(.17f,.244f),(.26f,.224f),(.36f,.205f));
            Cloth(Vector3.zero, .83f, Sash, .007f, (.216f,.256f),(.231f,.262f),(.268f,.256f),(.299f,.249f),(.32f,.243f));
            Cloth(Vector3.zero, .84f, Thread, .005f, (.227f,.264f),(.236f,.265f));
            Ellipsoid(new Vector3(-.098f,.258f,.204f),new Vector3(.075f,.037f,.054f),Sash,18);
            Ellipsoid(new Vector3(-.153f,.249f,.196f),new Vector3(.071f,.026f,.04f),Sash,16);
            Cloth(new Vector3(-.11f,0,.222f),.38f,Sash,.009f,(-.24f,.028f),(-.19f,.052f),(-.05f,.059f),(.125f,.054f),(.25f,.028f));
        }

        void TailorTrousers(Transform hip, Transform knee, Transform ankle)
        {
            var profile = new (float height, float radius)[]
            {
                (-.22f,.062f),(-.08f,.14f),(.14f,.183f),(.35f,.195f),(.55f,.19f),(.72f,.174f),
                (.82f,.157f),(.92f,.149f),(1.02f,.147f),(1.13f,.145f),(1.22f,.135f),(1.31f,.111f),(1.36f,.087f)
            };
            int firstFrame = frames.Count;
            foreach (var ring in profile)
                trouserRings.Add((Frame(hip.name+" trouser ring"),hip,knee,ankle,ring.height));

            Profile(40,profile.Length,(ring,angle) =>
            {
                var p = profile[ring];
                float fold = .013f * (Mathf.Sin(angle*6 + p.height*5) +
                    .48f*Mathf.Sin(angle*9 - p.height*8));
                float radius = p.radius + fold;
                return new Vector3(radius*Mathf.Cos(angle),p.height*TrouserReferenceLength,.94f*radius*Mathf.Sin(angle));
            },Robe,firstFrame);
        }

        // Guide the rings around the outside of a bent knee as one continuous surface.
        void FollowTrousers()
        {
            foreach (var ring in trouserRings)
            {
                var thigh = ring.knee.position-ring.hip.position;
                var shin = ring.ankle.position-ring.knee.position;
                var h = ring.height;
                Vector3 centre, tangent;
                const float kneeStart = .79f, kneeEnd = 1.23f;
                if (h < kneeStart)
                {
                    centre = ring.hip.position + thigh*h;
                    tangent = thigh;
                }
                else if (h > kneeEnd)
                {
                    centre = ring.knee.position + shin*(h-1);
                    tangent = shin;
                }
                else
                {
                    float t = Mathf.InverseLerp(kneeStart,kneeEnd,h);
                    var a = ring.knee.position - thigh*(1-kneeStart);
                    var b = ring.knee.position;
                    var c = ring.knee.position + shin*(kneeEnd-1);
                    var left = Vector3.Lerp(a,b,t);
                    var right = Vector3.Lerp(b,c,t);
                    centre = Vector3.Lerp(left,right,t);
                    tangent = right-left;
                }

                var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(root.right,tangent),tangent);
                ring.frame.SetPositionAndRotation(centre - rotation * (Vector3.up*h*TrouserReferenceLength),rotation);
            }
        }

        void Bandages(float depth, float startY, int count, float wide, float narrow, byte material)
        {
            const int sides = 24;
            int start = vertices.Count;
            for (int i = 0; i <= count; i++)
            {
                for (int j = 0; j <= sides; j++)
                {
                    float angle = j * (2 * Mathf.PI / sides);
                    float t = (i + j/(float)sides) / (count+1);
                    float y = Mathf.Lerp(startY,1.05f,t);
                    float thickness = .021f + .018f*(1-t);
                    float radius = Mathf.Lerp(wide,narrow,t);
                    for(int edge = 0; edge < 3; edge++)
                    {
                        float r = radius + (edge == 1 ? .006f : .002f);
                        Point(new Vector3(r*Mathf.Cos(angle),y+thickness*edge*.5f,depth*r*Mathf.Sin(angle)),
                            edge == 0 ? Collar : material);
                        if (j == 0 || edge == 0) continue;
                        int n = start + (i*(sides+1)+j)*3+edge;
                        Quad(n-4,n-3,n,n-1);
                    }
                }
            }
        }

        void SculptHead()
        {
            var profile = new (float y, float width, float depth, float shift)[]
            {
                (-.199f,.039f,.046f,-.037f),(-.15f,.066f,.063f,-.027f),(-.124f,.071f,.085f,.013f),
                (-.106f,.081f,.096f,.011f),(-.084f,.096f,.108f,.004f),(-.055f,.108f,.118f,0),
                (-.024f,.116f,.118f,-.003f),(.007f,.123f,.117f,-.004f),(.031f,.122f,.118f,-.006f),
                (.055f,.123f,.122f,-.01f),(.077f,.125f,.126f,-.016f),(.109f,.123f,.126f,-.017f),
                (.142f,.115f,.117f,-.022f),(.173f,.093f,.095f,-.022f),(.193f,.065f,.061f,-.023f),
                (.204f,.034f,.033f,-.027f),(.207f,.001f,.001f,-.028f)
            };
            // Interpolate the anatomical cross-sections; densely sample the face so the
            // eyelids, philtrum and lips belong to the skin rather than floating pieces.
            Vector3 Surface(float y, float angle)
            {
                int segment = 0;
                while (segment < profile.Length-2 && profile[segment+1].y < y) segment++;
                var a = profile[segment]; var b = profile[segment+1];
                float t = Mathf.InverseLerp(a.y,b.y,y);
                var prev=profile[Mathf.Max(0,segment-1)]; var next=profile[Mathf.Min(profile.Length-1,segment+2)];
                float Blend(float v0,float v1,float v2,float v3) => .5f*((2*v1)+(-v0+v2)*t+(2*v0-5*v1+4*v2-v3)*t*t+(-v0+3*v1-3*v2+v3)*t*t*t);
                var p = (y:y,width:Blend(prev.width,a.width,b.width,next.width),depth:Blend(prev.depth,a.depth,b.depth,next.depth),shift:Blend(prev.shift,a.shift,b.shift,next.shift));
                float x = p.width * Mathf.Cos(angle);
                float front = Mathf.Sin(angle);
                float z = p.shift + p.depth * front;
                if (front > 0)
                {
                    float lateral = Mathf.Abs(x);
                    float ridge = Bell(x,.018f) * (.027f*Bell(p.y+.002f,.060f) + .043f*Bell(p.y+.030f,.019f));
                    float wings = .015f*Bell(lateral-.023f,.012f)*Bell(p.y+.038f,.013f);
                    float cheeks = .013f*Bell(lateral-.076f,.034f)*Bell(p.y+.024f,.039f);
                    float socket = .021f*Bell(lateral-.051f,.029f)*Bell(p.y-.026f,.021f);
                    float brow = .012f*Bell(lateral-.054f,.037f)*Bell(p.y-.055f,.014f);
                    float upperLip = .013f*Bell(x,.036f)*Bell(p.y+.070f-.005f*Bell(x,.009f),.006f);
                    float lowerLip = .015f*Bell(x,.034f)*Bell(p.y+.083f,.008f);
                    float mouth = .007f*Bell(x,.041f)*Bell(p.y+.076f,.023f);
                    float philtrum = .004f*Bell(lateral-.006f,.003f)*Bell(p.y+.056f,.012f);
                    float chin = .011f*Bell(x,.043f)*Bell(p.y+.114f,.019f);
                    float crease = .005f*Bell(lateral-(.031f+(-p.y-.04f)*.34f),.005f)*Bell(p.y+.063f,.028f);
                    z += front * (ridge + wings + cheeks + brow + mouth + upperLip + lowerLip + philtrum + chin - socket - crease);
                }
                return new Vector3(x,p.y,z);
            }
            Vector3 Face(float x,float y)
            {
                // Evaluate the front surface at exactly the detail's horizontal coordinate.
                var centre=Surface(y,Mathf.PI*.5f);
                float width=Surface(y,0).x;
                return Surface(y,Mathf.Acos(Mathf.Clamp(x/width,-1,1)));
            }
            Profile(96,81,(ring,angle)=>Surface(Mathf.Lerp(profile[0].y,profile[profile.Length-1].y,ring/80f),angle),Bronze);

            for (int side = -1; side <= 1; side += 2)
            {
                Ellipsoid(new Vector3(.117f*side,-.008f,-.019f),new Vector3(.023f,.048f,.021f),Bronze,24);
                Ellipsoid(new Vector3(.132f*side,-.006f,-.004f),new Vector3(.007f,.027f,.006f),DarkBronze,16);
                Ridge(t => new Vector3(side*(.127f+.013f*Mathf.Sin(Mathf.PI*t)),.033f-.077f*t,
                    -.010f+.013f*Mathf.Sin(Mathf.PI*t)),.004f,Bronze,24);
                var iris = Face(.050f*side,.028f)+Vector3.forward*.004f;
                Ellipsoid(iris,new Vector3(.023f,.006f,.005f),DarkBronze,22);
                Ellipsoid(iris+new Vector3(-side*.002f,0,.004f),new Vector3(.006f,.0045f,.003f),Eye,16);
                for (int edge=-1;edge<=1;edge+=2)
                {
                    int lid = edge;
                    Ridge(t => iris+new Vector3(side*Mathf.Lerp(-.023f,.023f,t),
                        lid*.0065f*Mathf.Sin(Mathf.PI*t)+.0015f*(t-.5f),.004f-.003f*Mathf.Abs(2*t-1)),.0024f,Bronze,24);
                }
                Ridge(t => Face(side*Mathf.Lerp(.027f,.085f,t),.053f+.003f*Mathf.Sin(Mathf.PI*t)-.009f*t)+Vector3.forward*.002f,.003f,DarkBronze,24);
                Ellipsoid(Face(.020f*side,-.044f)+Vector3.forward*.001f,new Vector3(.005f,.002f,.002f),DarkBronze,14);
            }
            Ridge(t => Face(Mathf.Lerp(-.034f,.034f,t),-.077f+.002f*Mathf.Cos(t*Mathf.PI*2))+Vector3.forward*.0015f,.0013f,DarkBronze,32);
        }

        void Ridge(System.Func<float,Vector3> curve,float radius,byte material,int samples)
        {
            // Small cast details share the head's bone and material; no extra draw calls.
            Profile(8,samples+1,(row,angle) =>
            {
                float t = row/(float)samples;
                Vector3 tangent = (curve(Mathf.Min(1,t+.01f))-curve(Mathf.Max(0,t-.01f))).normalized;
                Vector3 normal = Vector3.Cross(tangent,Vector3.forward).normalized;
                Vector3 binormal = Vector3.Cross(tangent,normal);
                float r = radius*Mathf.Lerp(.20f,1,Mathf.Sin(Mathf.PI*t));
                return curve(t)+r*(normal*Mathf.Cos(angle)+binormal*Mathf.Sin(angle));
            },material);
        }

        static float Bell(float value,float width) => Mathf.Exp(-value*value/(width*width));

        void Ellipsoid(Vector3 centre,Vector3 scale,byte material,int sides)
        {
            const int rings = 10;
            Profile(sides,rings+1,(ring,angle) =>
            {
                float latitude = Mathf.Lerp(-1.568f,1.568f,ring/(float)rings);
                return centre+Vector3.Scale(scale,new Vector3(Mathf.Cos(latitude)*Mathf.Cos(angle),
                    Mathf.Sin(latitude),Mathf.Cos(latitude)*Mathf.Sin(angle)));
            },material);
        }

        void Cloth(Vector3 origin,float depth,byte material,float fold,params (float y,float radius)[] profile)
        {
            Profile(36,(profile.Length-1)*3+1,(ring,angle) =>
            {
                float section=ring/3f;
                int index=Mathf.Min(profile.Length-2,ring/3);
                float t=section-index;
                var a=profile[index];var b=profile[index+1];
                var p=(y:Mathf.Lerp(a.y,b.y,t),radius:Mathf.Lerp(a.radius,b.radius,t));
                float drape = (Mathf.Sin(angle*5 + p.y*5)*.55f + Mathf.Sin(angle*8 - p.y*9)*.28f +
                    Mathf.Sin(angle*3+section*.46f)*.35f)*fold;
                // Finer diagonal creases between the broad folds, diminishing at seams.
                drape += fold*.24f*Mathf.Sin(angle*11-p.y*17)*Mathf.Sin(Mathf.PI*section/(profile.Length-1));
                float radius = p.radius + drape * Mathf.InverseLerp(.025f,.105f,p.radius);
                return origin+new Vector3(radius*Mathf.Cos(angle),p.y,depth*radius*Mathf.Sin(angle));
            },material);
        }

        void Profile(int sides,int rings,System.Func<int,float,Vector3> position,byte material,int firstFrame = -1)
        {
            for (int row = 0; row < rings; row++)
            {
                int start = vertices.Count;
                for (int i = 0; i < sides; i++)
                {
                    Point(position(row,i * 2 * Mathf.PI / sides),material,firstFrame < 0 ? frames.Count-1 : firstFrame+row);
                    if (row == 0) continue;
                    int a = start+i, b = start+(i+1)%sides;
                    Quad(a-sides,a,b,b-sides);
                }
            }
        }

        void Point(Vector3 p,byte metal,int frame = -1)
        {
            vertices.Add(p);
            surfaceCoordinates.Add(p);
            metals.Add(new Color32(metal,0,0,255));
            weights.Add(new BoneWeight { boneIndex0=frame < 0 ? frames.Count-1 : frame, weight0=1 });
        }

        void Quad(int a,int b,int c,int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }

        void Turn(Vector3 origin,float depth,byte metal,params (float y,float radius)[] profile)
        {
            const int sides=16;
            for(int j=0;j<profile.Length;j++)
            {
                int start=vertices.Count;
                for(int i=0;i<sides;i++)
                {
                    float angle=i*Mathf.PI*2/sides;
                    float r=profile[j].radius;
                    Point(origin+new Vector3(r*Mathf.Cos(angle),profile[j].y,depth*r*Mathf.Sin(angle)),metal);
                    if(j==0)continue;
                    int a=start+i, b=start+(i+1)%sides;
                    Quad(a-sides,a,b,b-sides);
                }
            }
        }

        public void Follow(float nod)
        {
            var up = (neck.position-chest.position).normalized;
            if (Vector3.Dot(up,root.up) > .45f) up = Vector3.Slerp(up,root.up,.55f);
            var normal = Vector3.Cross(shoulderR.position-shoulderL.position,up).normalized;
            var rotation = Quaternion.LookRotation(normal,up);
            torso.SetPositionAndRotation(chest.position,rotation);
            hips.SetPositionAndRotation(pelvis.position,rotation);
            FollowTrousers();
            mask.SetPositionAndRotation(head.position+up*.115f,rotation*Quaternion.Euler(nod-4,0,0));
            foreach(var segment in segments)
            {
                var axis = segment.to.position-segment.from.position;
                segment.frame.SetPositionAndRotation(segment.from.position,Quaternion.FromToRotation(Vector3.up,axis));
                segment.frame.localScale = new Vector3(1,axis.magnitude,1);
            }
            for(int i=0;i<2;i++)
            {
                var forward=Vector3.ProjectOnPlane(toes[i].position-feet[i].position,root.up);
                if(forward.sqrMagnitude<.00001f) forward=root.forward;
                shoes[i].SetPositionAndRotation(feet[i].position,Quaternion.LookRotation(forward,root.up));
                var axis=fingers[i].position-wrists[i].position;
                palms[i].SetPositionAndRotation(wrists[i].position,
                    Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward,axis),axis));
            }
        }

        public void Dispose()
        {
            Object.Destroy(rig);
            Object.Destroy(mesh);
        }
    }
}
