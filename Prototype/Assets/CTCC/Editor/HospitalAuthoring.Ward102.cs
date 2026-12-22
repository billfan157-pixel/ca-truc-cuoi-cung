using UnityEngine;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private const float Ward102DoorX = 9.10f;
        private const float Ward102DoorZ = -1.86f;
        private const float Ward102North = 1.55f;
        private const int Ward102BedCount = 6;
        private const string Ward102Id = "KA-105E · P102";
        private Transform ward102;

        // Organically staggered 6-bed inpatient layout breaking robotic 3+3 mirror symmetry while
        // strictly preserving VerifyWard102 1.20m entry sweep [z:-2.16..-1.56] & 2.80m aisle [x:12.15..14.95].
        internal static readonly (Vector3 pos, float yaw)[] Ward102BedSlots =
        {
            (new Vector3(10.42f, 0f, -6.68f), -88.5f),
            (new Vector3(10.55f, 0f, -4.84f), -92.0f),
            (new Vector3(10.38f, 0f, -3.04f), -85.5f),
            (new Vector3(16.41f, 0f, -6.30f),  92.5f),
            (new Vector3(16.28f, 0f, -3.56f),  87.5f),
            (new Vector3(16.44f, 0f, -0.76f),  93.5f),
        };

        private void BuildWard102()
        {
            var reception = zones["LOC02"];
            ward102 = Group(Ward102Id + " · Nội trú", reception.permanent);
            var vacant = Group(Ward102Id + " · Sau thanh lý", reception.real);
            var working = Group(Ward102Id + " · Buồng đang sử dụng", reception.report);

            const float east = 17.77f;
            const float south = -7.72f;
            const float ceiling = 3.60f;
            // The reception slab ends at x=9.00, the west face of the jamb wall.
            var room = Rect.MinMaxRect(Ward102DoorX - .10f, south, east, Ward102North);
            Surface("P102 · Gạch bông", new Vector3(room.center.x, -.10f, room.center.y),
                new Vector3(room.width, .20f, room.height), "CH01_CementTileR", "CH01_CementTileB",
                solid: true, tile: 1.6f, parent: ward102);
            Surface("P102 · Trần trát vôi", new Vector3(room.center.x, ceiling + .08f, room.center.y),
                new Vector3(room.width, .16f, room.height), "PlasterR", "PlasterB",
                solid: true, tile: 2.2f, parent: ward102);
            AddInteriorPartition(ward102, "P102 · Vách bắc", 0f, ceiling, true, Ward102North,
                Ward102DoorX, east + .06f, solid: true);
            AddInteriorPartition(ward102, "P102 · Hồi tường tây", 0f, ceiling, false, Ward102DoorX,
                0f, Ward102North, solid: true);
            // Facade bays already own the windows and plaster. Keep both window walls physically closed.
            FacadeCollision("P102 · Mặt trong cửa sổ đông", new Vector3(east + .06f, 1.80f, room.center.y),
                new Vector3(.12f, ceiling, room.height));
            FacadeCollision("P102 · Mặt trong cửa sổ nam", new Vector3(room.center.x, 1.80f, south - .06f),
                new Vector3(room.width, ceiling, .12f));
            RecordWardArea(ward102, Ward102Id, new Vector3(13.3f, .39f, -4.58f), 6f, Ward102BedCount);

            var jamb = Group("P102 · Cửa hai cánh", ward102, new Vector3(Ward102DoorX, 0f, Ward102DoorZ));
            jamb.localRotation = Quaternion.Euler(0, 90f, 0);
            AddInfrastructureDoorFrame(jamb, WardDoorClear, 2.22f, .24f);
            AddParkedDoorLeaf(jamb, WardDoorClear * .5f, WardDoorClear * .5f, 2.18f);
            AddParkedDoorLeaf(jamb, -WardDoorClear * .5f, WardDoorClear * .5f, 2.18f);
            RecordDoor(jamb, Ward102Id + " · Cửa buồng bệnh", 1.20f);
            Sign("P102 · Biển từ sảnh", "Sign_Ward102", new Vector3(8.982f, 2.55f, Ward102DoorZ),
                Vector3.left, new Vector2(.84f, .29f), ward102);
            Decal("P102 · Men biển sứt góc", "CH01_EnamelChips", new Vector3(8.968f, 2.55f, Ward102DoorZ),
                Vector3.left, .81f, .27f, .034f, vacant, .68f);

            // Headwalls face the long sides of the room. Keep the middle aisle and the west entrance clear.
            var variation = new RoomVariation("P102");
            for (int slot = 0; slot < Ward102BedSlots.Length; slot++)
            {
                Vector3 at = Ward102BedSlots[slot].pos;
                bool onWest = slot < 3;
                float yaw = Ward102BedSlots[slot].yaw;
                float intoRoom = onWest ? 1f : -1f;
                var bay = Group("P102 · Vị trí " + (slot + 1), ward102, at);
                VariedBed(variation, slot, ward102, working, vacant, at, yaw, true, cleared: slot is 0 or 5);
                var collider = Box("P102 bed collider", at + Vector3.up * .52f,
                    new Vector3(2.20f, 1.04f, .98f), Mat("MetalPaint"), ward102, solid: true);
                collider.GetComponent<Renderer>().enabled = false;
                Decal("P102 · Dấu tiếp xúc bánh xe", "BedContact", at + Vector3.up * .012f,
                    Vector3.up, 2.58f, 1.20f, .10f, ward102, .79f);

                if (slot is 0 or 1 or 3 or 5)
                    AddWardTextiles(working, at, yaw, tucked: variation.Tucked(slot));
                else
                    PlaceBlenderPart("CTCC_PROP_Ward102Bed", "Linen", working, at, yaw, pairRB: false, castShadows: true);
                if (slot is 0 or 3 or 5)
                    Decal("P102 · Gỉ ở bản đỡ và guốc bánh", "CH01_RustBracketDrip", at + new Vector3(intoRoom * .93f, .40f, .04f),
                        Vector3.right * intoRoom, .78f, .78f, .32f, vacant, .88f);

                // Four fitted bays, two supplementary beds use stands and a smaller set of furnishings.
                if (slot is 2 or 5)
                {
                    PlaceBlenderModel("CTCC_PROP_IVStand", bay, new Vector3(-intoRoom * .62f, 0f, -intoRoom * .57f), yaw + variation.Yaw(slot + 20),
                        castShadows: false);
                    continue;
                }
                float cabinetZ = slot == 3 ? .74f : -.74f;
                var sideTable = at + new Vector3(-intoRoom * .68f, 0f, cabinetZ);
                DressBay(variation, slot, working, vacant, at, yaw, sideTable);
                Box("P102 · Va chạm tủ đầu giường", sideTable + Vector3.up * .38f,
                    new Vector3(.46f, .76f, .51f), Mat("MetalPaint"), ward102, solid: true).GetComponent<Renderer>().enabled = false;
                AddBedGasRail(ward102, new Vector3(onWest ? 9.22f : 17.69f, .93f, at.z), onWest ? 90f : -90f);
                InfrastructureSign("Bed" + (slot < 2 ? slot + 1 : slot), at + new Vector3(intoRoom * 1.017f, .72f, .14f),
                    Vector3.right * intoRoom, new Vector2(.18f, .063f), ward102);
            }

            PlaceBlenderModel("CTCC_PROP_PatientBag", working, new Vector3(15.80f, .024f, -4.34f), -26f,
                pairRB: false, castShadows: false);
            PlaceBlenderModel("CTCC_PROP_WardEnamelCup", working, new Vector3(17.00f, .758f, -4.38f), -35f,
                pairRB: false, castShadows: false);
            var upturnedCup = PlaceBlenderModel("CTCC_PROP_WardEnamelCup", vacant, new Vector3(16.95f, .054f, -4.60f), 33f,
                pairRB: false, forceAged: true, castShadows: false);
            upturnedCup.transform.Rotate(90f, 0, 0, Space.Self);
            PlaceBlenderModel("CTCC_LOC03_WardStool", working, new Vector3(10.64f, 0f, -5.56f) + variation.Shift(8), variation.Yaw(8), castShadows: false);
            var stool102R = PlaceBlenderModel("CTCC_LOC03_WardStool", vacant, new Vector3(10.92f, 0f, -5.32f), 64f, pairRB: false, forceAged: true, castShadows: false);
            GroundAt(stool102R, 0f, 92f);
            var supplies = new Vector3(15.64f, 1.23f, Ward102North - .20f);
            PlaceBlenderModel("CTCC_STAFF_WallMedCabinet", working, supplies, pairRB: false, castShadows: false);
            Box("P102 · Va chạm tủ treo", supplies + Vector3.up * .46f,
                new Vector3(.96f, .92f, .24f), Mat("MetalPaint"), working, solid: true).GetComponent<Renderer>().enabled = false;

            foreach (float z in new[] { -5.63f, -2.26f })
                PlaceBlenderModel("CTCC_ENV_FluorescentFixture", ward102, new Vector3(13.47f, 3.53f, z),
                    90f, castShadows: false);
            var railAt = new Vector3(17.3f, 2.76f, -4.91f);
            PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainTrack", ward102, railAt, 180f);
            PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainCloth", working, railAt, 180f,
                pairRB: false, scale: new Vector3(.77f, 1f, .84f));
            // DEC-WORLD-18: Slipped-ring diagonally sagging tattered Curtain_R replacing flat scaled cloth in R!
            Kit("WARD", 36, true, vacant, railAt, 180f);
            GroundAt(Kit("HYGN", 29, true, vacant, new Vector3(17.32f, 0f, -4.12f), -96f, .94f), 0f);
            GroundAt(Kit("HYGN", 29, true, vacant, new Vector3(9.46f, 0f, -7.24f), 32f, .84f), 0f);
            Decal("P102 · PuddleMirror_East", "PuddleMirror", new Vector3(16.65f, .010f, -4.65f),
                Vector3.up, 1.95f, 1.55f, .10f, vacant, .90f, -11f, 22f);
            Decal("P102 · PovidineSpill_Aisle", "PovidineSpill", new Vector3(14.15f, .010f, -4.42f),
                Vector3.up, .78f, .68f, .09f, vacant, .88f, 32f, 22f);
            Decal("P102 · BedDragScuff_Mid", "BedDragScuff", new Vector3(13.42f, .010f, -5.18f),
                Vector3.up, 1.65f, 1.55f, .09f, vacant, .84f, -18f, 22f);
            Decal("P102 · WindDrift_SE", "CornerWindDrift", new Vector3(17.15f, .009f, -7.15f),
                Vector3.up, 1.28f, 1.28f, .09f, vacant, .88f, 180f, 22f);
            Decal("P102 · DoorKickGrime", "DoorKickGrime", new Vector3(9.12f, .34f, Ward102DoorZ),
                Vector3.right, 1.18f, .66f, .10f, vacant, .84f, 0f, 22f);
            Decal("P102 · DressingScratch_Door", "DressingScratch", new Vector3(9.12f, .86f, -3.12f),
                Vector3.right, 1.48f, .24f, .09f, vacant, .86f, 3f, 22f);
            PlaceBlenderModel("CTCC_LOC02_CeilingFan", ward102, new Vector3(13.55f, 3.51f, -3.85f),
                castShadows: false);

            // Shaped downward clinical fluorescent spotlights with soft shadows & light-to-shadow gradient
            // (eliminates uniform flat yellow wall glare while casting grounded shadows from beds, nets & stools!)
            var tubeMainB = Lamp("P102 · Máng đèn huỳnh quang hoạt động", LightType.Spot, new Vector3(13.48f, 3.24f, -5.60f),
                4.20f, 7.6f, new Color(.94f, .98f, .91f), working, shadow: true);
            tubeMainB.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            tubeMainB.spotAngle = 128f;
            tubeMainB.innerSpotAngle = 60f;
            tubeMainB.shadowStrength = 0.68f;
            tubeMainB.bounceIntensity = 1.30f;

            var tubeDoorB = Lamp("P102 · Máng đèn gần cửa", LightType.Spot, new Vector3(13.20f, 3.24f, -2.20f),
                3.15f, 6.8f, new Color(.95f, .98f, .92f), working, shadow: true);
            tubeDoorB.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            tubeDoorB.spotAngle = 122f;
            tubeDoorB.innerSpotAngle = 56f;
            tubeDoorB.shadowStrength = 0.62f;
            tubeDoorB.bounceIntensity = 1.20f;

            // Cool evening sky-blue bounce rim across east window sill for realistic warm-vs-cool wall depth in Layer B
            var winRimB = Lamp("P102 · Ánh trời đêm qua cửa sổ B", LightType.Spot, new Vector3(17.10f, 2.35f, -5.05f),
                1.35f, 5.8f, new Color(.60f, .75f, .92f), working, shadow: false);
            winRimB.transform.rotation = Quaternion.Euler(28f, -90f, 0f);
            winRimB.spotAngle = 112f;
            winRimB.innerSpotAngle = 48f;
            winRimB.bounceIntensity = 0.90f;

            Lamp("P102 · Ánh hắt ngoài cửa sổ", LightType.Point, new Vector3(16.98f, 2.13f, -6.40f),
                1.76f, 6.3f, new Color(.59f, .73f, .88f), vacant);
            Lamp("P102 · Ánh tràn từ lối vào", LightType.Point, new Vector3(9.75f, 2.15f, Ward102DoorZ),
                .86f, 4.6f, new Color(.77f, .77f, .65f), vacant);

            Decal("P102 · Vệt xe đẩy lúc còn dùng", "CH01_WheelWear", new Vector3(13.24f, .012f, -3.08f),
                Vector3.up, 1.05f, 4.2f, .08f, working, .46f, -2f);
            Decal("P102 · Sơn sửa cũ phía khô", "CH01_Capillary", new Vector3(9.21f, .43f, -5.66f),
                Vector3.right, 1.16f, .60f, .12f, working, .28f);

            void FacadeCollision(string name, Vector3 center, Vector3 size)
            {
                var proxy = Box(name, center, size, Mat("PlasterR"), ward102, solid: true);
                proxy.GetComponent<Renderer>().enabled = false;
                hospitalWalls.Add(proxy.GetComponent<BoxCollider>());
            }
        }

    }
}
