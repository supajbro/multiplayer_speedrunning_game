using UnityEngine;
using UnityEditor;
using System.Text;

namespace Project.Player.Editor
{
    public static class MovementChecks
    {
        [MenuItem("Tools/Player/Check default course in Play Mode")]
        public static void Run() => Debug.Log(Check());

        public static string Check()
        {
            var runner = Object.FindFirstObjectByType<PlayerMotor>();
            if (!Application.isPlaying || !runner || runner.gameObject.scene.name != "PlayerMovementTest")
                return "Open PlayerMovementTest in Play mode first.";
            var m = Object.Instantiate(runner);
            try { return Exercise(m); }
            finally { Object.DestroyImmediate(m.gameObject); }
        }

        static string Exercise(PlayerMotor m)
        {
            var log = new StringBuilder();
            void Test(string name, bool ok) => log.AppendLine((ok ? "PASS " : "FAIL ") + name);
            float dt = 1 / m.settings.tickRate;
            var forward = Vector3.forward;
            PlayerInputSnapshot input = default;
            void Start(float x=0,float z=0,float y=.015f,int count=3)
            {
                m.Restore(new MovementState { position=new Vector3(x,y,z), rotation=Quaternion.identity,
                    aim=forward, groundNormal=Vector3.up, balloons=count });
                input = new PlayerInputSnapshot { aim=forward, move=forward, jumpHeld=true };
                Physics.SyncTransforms();
            }
            MovementState Step(int ticks=1)
            {
                for(int i=0;i<ticks;i++)
                {
                    m.Simulate(input,dt);
                    input.jumpPressed=input.dive=false;
                }
                return m.Capture();
            }
            foreach(int fps in new[]{30,60,144})
            {
                Start();
                float peak=0;
                int tick=0;
                for(int frame=1;frame<=fps*2;frame++)
                    while(tick < frame*120/fps)
                    {
                        input.jumpPressed=tick++==30;
                        peak=Mathf.Max(peak,Step().position.y-.015f);
                    }
                var end=m.Capture();
                Test($"{fps} fps peak {peak:F3} distance {end.position.z:F3}",Mathf.Abs(peak-3.5f)<.01f && end.grounded && Mathf.Abs(end.position.z-19.04f)<.02f);
            }
            Start();
            input.move=Vector3.right+forward;
            Test("diagonal",Step(40).velocity.magnitude<=10.001f);
            Start();
            var boosted = Step(40);
            boosted.dartBoost = .6f;
            boosted.dartCooldown = 2;
            m.Restore(boosted);
            var running = Step(40);
            Test("pop raises running speed", Mathf.Abs(running.velocity.z - 11.5f) < .001f);
            var coast = Step(40);
            Test("pop expires into overspeed drag", coast.dartBoost == 0 && coast.dartCooldown > 0 &&
                coast.velocity.z < 11.5f && coast.velocity.z > 10);
            m.Restore(running);
            var replayed = Step(40);
            Test("pop restore", replayed.velocity == coast.velocity && replayed.dartCooldown == coast.dartCooldown);
            Start();
            Step(40);
            input.slide=input.jumpPressed=true;
            Test("slide jump",Step().velocity.z>11);
            input.jumpPressed=true;
            var air=Step();
            Test("no double jump",Step().velocity.y<air.velocity.y);
            input.jumpHeld=false;
            Test("cut",Step().velocity.y<6);
            input.dive=true;
            var dive=Step();
            input.dive=true;
            Test("one dive",dive.mode==MovementMode.Dive && Step().velocity.y<dive.velocity.y);
            m.balloons.SetBalloonCount(1);
            var changed=Step();
            Test("profile swap",changed.spentDive && changed.balloons==1 && changed.velocity.z==dive.velocity.z);
            int lost=0;
            m.balloons.AllBalloonsLost+=()=>lost++;
            m.balloons.SetBalloonCount(0);
            m.balloons.PopBalloon();
            input.dive=input.jumpPressed=true;
            Test("zero",lost==1 && !Step().CanJump && !m.Capture().CanDive);
            int delay = Mathf.RoundToInt(3 * m.settings.tickRate);
            int respawns = 0;
            m.Respawned += () => respawns++;
            var dead = m.Capture();
            Test("balloon loss waits", Step(delay-2).position == dead.position &&
                m.IsRespawning && respawns == 0 && m.balloons.Count == 0);
            Test("balloon respawn at 3s", Step().position == m.spawn.position &&
                !m.IsRespawning && respawns == 1 && m.balloons.Count == 3);
            input.setCount=true;
            input.count=0;
            m.Simulate(input,dt,true);
            Test("silent replay",lost==1 && m.Capture().balloons==0);
            Start(28,6);
            var stair=Step(220);
            Test("stairs "+stair.position,stair.position.y>4.9f);
            Start(-17,6);
            var ramp=Step(200);
            Test("ramp "+ramp.position,ramp.position.y>4.9f);
            input.slide=true;
            var down=Step(115);
            Test("downhill "+down.velocity,down.velocity.z>10);
            Start(10,9);
            Step(50);
            input.slide=true;
            var tunnel=Step(47);
            input.slide=false;
            Test("tunnel "+tunnel.position,tunnel.low && Step().low && Step(80).position.z>18 && !m.Capture().low);
            var camera=m.GetComponentInChildren<OrbitCamera>();
            camera.Present(tunnel.position,Quaternion.Euler(13,0,0),tunnel,dt);
            Test("camera below roof",camera.transform.position.y<1.18f &&
                !Physics.CheckSphere(camera.transform.position,m.settings.cameraRadius,m.settings.solids));
            Start(-7.56f,16,2);
            input.jumpPressed=true;
            var wall=Step();
            Test("wall "+wall.velocity,wall.velocity.x<0 && wall.velocity.y>0 && !m.TryWall(out _));
            input.move=Vector3.left;
            Step(32);
            input.jumpPressed=true;
            Test("opposing walls",Step().velocity.x>0);
            Start(0,66);
            input.dive=true;
            Step();
            input.slide=false;
            for(int i=0;i<120 && !m.Capture().grounded;i++) Step();
            Test("dive slide",m.Capture().mode==MovementMode.Slide);
            var ledge = new GameObject("Ledge check").AddComponent<BoxCollider>();
            try
            {
                ledge.size = new Vector3(4, 6, 4);
                ledge.transform.position = new Vector3(100, -3, 2);
                foreach (bool diveLow in new[] { false, true })
                foreach (bool corner in new[] { false, true })
                {
                    var direction = corner ? (forward + Vector3.right).normalized : forward;
                    Start(corner ? 98 - .45f * direction.x : 100, -.45f * direction.z, -.11f, 2);
                    input.move = direction;
                    var approach = m.Capture();
                    approach.velocity = direction * (diveLow ? 18 : 12) + Vector3.down * 5;
                    approach.mode = diveLow ? MovementMode.Dive : MovementMode.Air;
                    approach.spentDive = approach.low = diveLow;
                    m.Restore(approach);
                    // Check clearance while the capsule is still beside the wall.
                    var miss = Step(36);
                    Test($"fall past {(corner ? "corner" : "edge")} ({approach.mode}) {miss.position}",
                        !miss.grounded && miss.position.y < -2 &&
                        Vector3.Distance(miss.position, ledge.ClosestPoint(miss.position)) >= m.settings.radius - .001f);
                }
            }
            finally { Object.DestroyImmediate(ledge.gameObject); }
            foreach(var platform in m.platforms)
            {
                Vector3 pos=platform.transform.position;
                Start(pos.x,pos.z,pos.y+.265f);
                input.move=Vector3.zero;
                Step();
                try
                {
                    platform.transform.position+=platform.travel.normalized*.04f;
                    Physics.SyncTransforms();
                    var riding=Step();
                    Test("ride "+platform.name,riding.platformId==platform.platformId &&
                        (riding.position-platform.transform.position-Vector3.up*.265f).magnitude<.001f);
                }
                finally { platform.transform.position=pos; Physics.SyncTransforms(); }
            }
            Start(0,0,.45f);
            var fall=m.Capture();
            fall.velocity=Vector3.down*6;
            m.Restore(fall);
            input.jumpPressed=true;
            Test("buffer",Step(14).velocity.y>0);
            Start(20,16);
            Step(30);
            var edge=m.Capture();
            input.jumpPressed=true;
            Test("coyote",!edge.grounded && Step().velocity.y>0);
            Start();
            Step(40);
            for (int i=0;i<100;i++)
            {
                input.slide=i%2==0;
                Step();
            }
            Test("slide spam",m.Capture().velocity.magnitude<=10.001f);
            Start();
            var fast=m.Capture();
            fast.velocity=forward*100;
            m.Restore(fast);
            Test("speed ceiling",Step().velocity.z<=m.settings.hardLimit);
            Start(0,0,-15);
            var halfway = Step(delay/2);
            Test("fall countdown", Mathf.Abs(m.RespawnRemaining - 1.5f) < .001f && !halfway.CanDive);
            input.reset = true;
            Test("fall waits despite reset", Step(delay/2-1).position == halfway.position && respawns == 1);
            input.reset = false;
            Test("fall respawn at 3s", Step().position == m.spawn.position && respawns == 2 && !m.IsRespawning);
            m.Restore(halfway);
            for (int i=0; i<delay/2; i++) m.Simulate(default,dt,true);
            Test("replay countdown", m.Capture().position == m.spawn.position && respawns == 2);
            Start();
            Step(50);
            var checkpoint=m.Capture();
            var expected=Step(50);
            m.Restore(checkpoint);
            Test("restore",Step(50).position==expected.position);
            long before=System.GC.GetAllocatedBytesForCurrentThread();
            Step(100);
            long bytes=System.GC.GetAllocatedBytesForCurrentThread()-before;
            Test("steady run allocated "+bytes,bytes==0);
            return log.ToString();
        }
    }
}
