using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Stands in the real rooms of the White House map: is each one indoors or out, does it have its bed, and is the telephone of the Oval Office heard in every room of the West Wing and not in the state rooms?
    ///   python3 -I Tools/u.py play HouseRooms .swarm/rooms --seconds 200
    /// </summary>
    public class HouseRooms : TapeScenario
    {
        public override string Scene => "ZM_WhiteHouse";
        static readonly (string name, Vector3 at, bool indoor, HouseAmbience.Zone zone)[] Rooms =
        {
            ("entrance_hall", new Vector3(0, 1.7f, 6), true, HouseAmbience.Zone.State), ("blue_room", new Vector3(0, 1.7f, -7), true, HouseAmbience.Zone.State), ("dining", new Vector3(-19, 1.7f, -7), true, HouseAmbience.Zone.State), ("ball_room", new Vector3(19, 1.7f, 3), true, HouseAmbience.Zone.State),
            ("lawn", new Vector3(8, 0.5f, -36), false, HouseAmbience.Zone.Snow), ("rose_garden", new Vector3(-32, 0.5f, -4), false, HouseAmbience.Zone.Snow), ("west_corridor", new Vector3(-50, 0.5f, 1), true, HouseAmbience.Zone.West), ("oval_office", new Vector3(-45, 0.5f, -7.5f), true, HouseAmbience.Zone.West), ("east_wing", new Vector3(49, 0.5f, 1), true, HouseAmbience.Zone.East),
            ("bunker", new Vector3(49, -3.9f, 0), true, HouseAmbience.Zone.Bunker), ("situation", new Vector3(-55, -3.9f, -9), true, HouseAmbience.Zone.Bunker), ("vault", new Vector3(3, -3.9f, 1), true, HouseAmbience.Zone.Tunnel), ("upstairs", new Vector3(3, 7.1f, 0.5f), true, HouseAmbience.Zone.Upstairs), ("balcony", new Vector3(0, 7.1f, -14), false, HouseAmbience.Zone.Snow),
        };

        public override IEnumerator Run(ScenarioRunner t)
        {
            Runner = t; var cam = new GameObject("Ears").AddComponent<Camera>().transform; Local.View = cam.GetComponent<Camera>(); t.Expect(HouseAmbience.Here, "the map says that it is the White House: " + MapInfo.Current.ambienceCue); if (!HouseAmbience.Here) yield break;
            t.Expect(AudioService.Tape(true), "recording instead of playing out loud"); var a = AudioService.Instance; var house = a.GetComponent<HouseAmbience>();
            foreach (var (name, at, indoor, zone) in Rooms)
            {
                cam.position = at; yield return Record("room_" + name, 6f, _ => { }); t.Expect(house.At == zone && a.Room.Indoor > 0.9f == indoor && a.Room.Indoor < 0.1f == !indoor, $"{name}: {house.BedNow}, indoors {a.Room.Indoor:0.00}, walls at {a.Room.Size:0.0} m, {Loud:0.0} dB");
            }
            var phone = new Vector3(-45, 0f, -9); foreach (var m in MapMarker.Find(MarkerType.ZmQuest)) if (m.id == "phone") phone = m.transform.position;
            foreach (var (name, at, heard) in new[] { ("west_corridor", new Vector3(-50, 0.5f, 1), true), ("cabinet", new Vector3(-58, 0.5f, 5), true), ("west_far_corner", new Vector3(-60, 0.5f, -11), true), ("entrance_hall", new Vector3(0, 1.7f, 6), false) })
            {
                cam.position = at; yield return Record("settle", 2f, _ => { }); yield return Record("still_" + name, 5f, _ => { }); var still = Loud; var ring = a.PlayLoop(WhCues.PhoneRing, phone); yield return Record("phone_" + name, 5.5f, _ => { }); ring.Stop(); var over = Loud - still;
                t.Expect(heard ? over > 3f : over < 8f, $"the telephone, {Vector3.Distance(at, phone):0} m away in {name}: {over:+0.0;-0.0} dB over the room");
            }
            AudioService.Tape(false);
        }
    }
}
