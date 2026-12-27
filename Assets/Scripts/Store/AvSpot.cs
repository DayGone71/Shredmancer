using Shredmancer.Room;
using UnityEngine;

namespace Shredmancer.Store
{
    // One control on the desks in the basement.
    public class AvSpot : RoomSpot
    {
        public enum Control { Look, Smoke, Lights, Sound }

        public AvRig rig;
        public Control control;

        void Update()
        {
            switch (control)
            {
                case Control.Look: prompt = $"change the lights   ({rig.LookName})"; break;
                case Control.Smoke: prompt = $"push the smoke fader   ({Percent(rig.smoke)})"; break;
                case Control.Lights: prompt = $"push the light fader   ({Percent(rig.lights)})"; break;
                case Control.Sound: prompt = rig.SoundOn ? $"stop \"{rig.RiffName}\"" : "play a riff through the big speakers"; break;
            }
        }

        static string Percent(float level) => Mathf.RoundToInt(level * 100f) + "%";

        public override void Use(RoomPlayer player)
        {
            switch (control)
            {
                case Control.Look: rig.NextLook(); break;
                case Control.Smoke: rig.NextSmoke(); break;
                case Control.Lights: rig.NextLights(); break;
                case Control.Sound:
                    if (rig.SoundOn) rig.StopSound();
                    else player.hud.Panel.AskWhichRiff(PlayerSave.Current.lastRiff, name =>
                    {
                        string problem = rig.PlaySound(name);
                        if (problem != null) player.hud.Say(problem);
                        else PlayerSave.Current.RememberRiff(name);
                    });
                    break;
            }
        }
    }
}
