using UnityEngine;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private const float WardPartition = .16f;
        private const float WardDoorClear = 1.28f;
        private const float WcDoorClear = .86f;
        private const float Ward101WcDoorZ = 7.37f;
        private const float LiftWestX = -11.00f;
        private const float LiftZ = 6.65f;
        private const float LiftWidth = 1.56f;
        private const float AmbulanceDoorClear = 2.06f;

        private void InfrastructureSign(string key, Vector3 at, Vector3 normal, Vector2 size, Transform parent)
        {
            string map = "Sign_AnSinh_" + key;
            if (!materials.ContainsKey(map))
            {
                var texture = Tex(map);
                if (!texture) throw new System.InvalidOperationException("Missing hospital signage: " + map);
                var material = Lit(map, 1f, 1f, 1f, smooth: .23f, twoSided: true);
                material.SetTexture("_BaseMap", texture);
                UnityEditor.EditorUtility.SetDirty(material);
            }
            Sign(key, map, at, normal, size, parent, metalBacking: false);
        }

        private void BuildCoreHospitalInfrastructure()
        {
            var reception = zones["LOC02"].permanent;
            // The east pilaster ends at z=-5.18. The bay between it and the rules board stays visible from reception.
            var directory = Group("An Sinh · Chỉ dẫn khoa phòng", reception, new Vector3(8.955f, 2.19f, -4.60f));
            Box("Directory frame", Vector3.zero, new Vector3(.055f, .81f, 1.08f), Mat("Wood"), directory, isStatic: true);
            InfrastructureSign("Floors", new Vector3(-.031f, 0, 0), Vector3.left, new Vector2(1.04f, .78f), directory);
            InfrastructureSign("Exit", new Vector3(-.98f, 2.74f, -4f), Vector3.right, new Vector2(.78f, .25f), reception);

            var ground = zones["LOC03"].permanent;
            AddWardWC(ground, "P101 · Vệ sinh liền phòng", new Vector3(13.8f, 0, 6.92f), 90f, 2.30f, 2.38f,
                doorX: 6.92f - Ward101WcDoorZ, existingFront: true);
            // The existing F101 displays and outlets own the numbered positions in 101.
            AddBedGasRail(ground, new Vector3(7.90f, 1.38f, 2.00f), 0f);
            var wardB = zones["LOC03"].report;
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_PatientBag", wardB, new Vector3(12.90f, .01f, 7.72f), -12f,
                pairRB: false, castShadows: false));
            InfrastructureSign("Family", new Vector3(13.68f, 1.25f, 5.66f), Vector3.left, new Vector2(.38f, .13f), ground);

            var er = zones["LOC04"].permanent;
            InfrastructureSign("SideER", new Vector3(4f, 2.48f, 15.886f), Vector3.back, new Vector2(1.12f, .35f), er);
            InfrastructureSign("SideER", new Vector3(.05f, 2.48f, 15.886f), Vector3.back, new Vector2(1.05f, .32f), er);

            var upper = zones["LOC05"];
            AddLiftLanding(upper.permanent, upper.real, upper.report, WardLevel);
            var fireDoor = Group("S1 · Cửa ngăn cháy giữ mở", upper.permanent, new Vector3(-3.50f, WardLevel, 37.05f));
            fireDoor.localRotation = Quaternion.Euler(0, 90f, 0);
            AddInfrastructureDoorFrame(fireDoor, 1.82f, 2.25f, .16f);
            AddParkedDoorLeaf(fireDoor, .91f, .91f, 2.19f, isFireDoor: true);
            AddParkedDoorLeaf(fireDoor, -.91f, .91f, 2.19f, isFireDoor: true);
            InfrastructureSign("FireDoor", new Vector3(0, 2.49f, .108f), Vector3.forward, new Vector2(.96f, .30f), fireDoor);
            InfrastructureSign("Exit", new Vector3(0, 2.92f, .106f), Vector3.forward, new Vector2(1.07f, .33f), fireDoor);
            AddFirePoint(upper.permanent, new Vector3(7.38f, WardLevel, 32.66f), 90f);

            var overflow = Group("LOC05 · Giường kê hành lang và đồ người nhà (B)", upper.report);
            var overflowBed = new Vector3(6.87f, WardLevel, 36.86f);
            PlaceBlenderModel("CTCC_PROP_WardBed", overflow, overflowBed, 180f, pairRB: false, castShadows: false);
            Box("Giường kê hành lang · va chạm", overflowBed + Vector3.up * .42f,
                new Vector3(.88f, .84f, 2.06f), Mat("MetalPaint"), overflow, solid: true).GetComponent<Renderer>().enabled = false;
            PlaceBlenderModel("CTCC_PROP_WashbasinAndMat", overflow, new Vector3(.45f, WardLevel + .012f, 35.30f), -12f,
                pairRB: false, castShadows: false);
            PlaceBlenderModel("CTCC_LOC03_WardStool", overflow, new Vector3(7.02f, WardLevel, 35.58f), 17f,
                pairRB: false, castShadows: false);
            PlaceBlenderModel("CTCC_PROP_WardEnamelCup", overflow, new Vector3(7.02f, WardLevel + .44f, 35.58f), -32f,
                pairRB: false, castShadows: false);
        }

        private void AddLiftLanding(Transform permanentRoot, Transform realRoot, Transform reportRoot, float floor)
        {
            var basePoint = new Vector3(LiftWestX, floor, LiftZ);
            var frame = Group("Thang cáng · Cửa tầng và sill", permanentRoot, basePoint);
            frame.localRotation = Quaternion.Euler(0, 90f, 0);
            AddInfrastructureDoorFrame(frame, LiftWidth, 2.20f, .15f);
            for (int side = -1; side <= 1; side += 2)
                Surface("Cánh trượt thang cáng", new Vector3(side * .39f, 1.1f, -.036f),
                    new Vector3(.772f, 2.20f, .075f), "MetalOld", "MetalPaint", parent: frame);
            Box("Sill rãnh dẫn cánh trượt", new Vector3(0, .012f, -.09f), new Vector3(1.64f, .024f, .18f), Mat("Steel"), frame);
            Box("Hộp gọi tầng", new Vector3(-.97f, 1.18f, -.085f), new Vector3(.11f, .27f, .065f), Mat("Steel"), frame);
            Box("Nút gọi tầng", new Vector3(-.97f, 1.16f, -.124f), new Vector3(.043f, .043f, .014f), Mat("Black"), frame);
            InfrastructureSign("Lift", new Vector3(0, 2.55f, -.105f), Vector3.back, new Vector2(1.12f, .35f), frame);
            InfrastructureSign("LiftClosed", basePoint + new Vector3(-.092f, 1.54f, 0), Vector3.left, new Vector2(.77f, .24f), realRoot);
            Box("Đèn báo gọi thang · B", basePoint + new Vector3(-.128f, 1.24f, .97f),
                new Vector3(.012f, .029f, .039f), Mat("LiveTube"), reportRoot);
        }

        private void AddClosedPharmacy(Transform realRoot, Vector3 counter)
        {
            var shutter = Group("Nhà thuốc · Cửa quầy đã hạ (R)", realRoot, counter);
            shutter.localRotation = Quaternion.Euler(0, 90f, 0);
            const float shutterFront = -.49f;
            Box("Mặt cửa cuốn nhà thuốc", new Vector3(0, 1.60f, shutterFront), new Vector3(3.53f, 1.23f, .058f), Mat("MetalOld"), shutter);
            for (int i = 0; i < 16; i++)
                Box("Gân cửa cuốn", new Vector3(0, 1.02f + i * .075f, shutterFront - .031f),
                    new Vector3(3.52f, .016f, .018f), Mat("Frame"), shutter);
            InfrastructureSign("PharmacyClosed", new Vector3(0, 1.58f, shutterFront - .046f), Vector3.back, new Vector2(1.24f, .39f), shutter);
        }

        private void AddAmbulanceEntrance(Transform parent, Transform realRoot, Transform reportRoot, float centerZ, float bayWidth)
        {
            var origin = new Vector3(43f, .20f, centerZ);
            var portal = Group("KD-101 · Cửa chính mái đón xe", parent, origin);
            portal.localRotation = Quaternion.Euler(0, 90f, 0);
            const float portalHeight = 2.38f;
            float sideSpan = (bayWidth - AmbulanceDoorClear) * .5f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float sideCenter = sign * (AmbulanceDoorClear * .5f + sideSpan * .5f);
                Surface("Pano cố định · chân", new Vector3(sideCenter, .47f, 0), new Vector3(sideSpan, .94f, .184f),
                    "DadoR", "DadoB", solid: true, parent: portal);
                Box("Kính pano hông", new Vector3(sideCenter, 1.66f, 0), new Vector3(sideSpan, 1.44f, .027f), Mat("FrostedGlass"), portal);
            }
            AddInfrastructureDoorFrame(portal, AmbulanceDoorClear, portalHeight, .18f);
            Surface("Lanh tô cửa cáng", new Vector3(0, 3.22f, 0), new Vector3(bayWidth, 1.62f, .184f),
                "PlasterR", "PlasterB", solid: true, parent: portal);
            Box("Dốc ngưỡng trước cửa cáng", new Vector3(44.02f, .02f, centerZ), new Vector3(2.1f, .16f, 2.35f),
                Mat("ExteriorConcreteR"), parent, solid: true, isStatic: true).transform.localRotation = Quaternion.Euler(0, 0, -5.5f);
            InfrastructureSign("Emergency", new Vector3(0, 2.86f, .105f), Vector3.forward, new Vector2(1.76f, .54f), portal);
            var inUse = Group("Hai cánh kính trượt mở · B", reportRoot, origin);
            var shuttered = Group("Cửa xe cáng đóng · R", realRoot, origin);
            inUse.localRotation = shuttered.localRotation = portal.localRotation;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                AddAmbulanceDoorLeaf(inUse, sign * 1.55f, .115f);
                AddAmbulanceDoorLeaf(shuttered, sign * .51f, -.016f);
            }
            Box("Va chạm hai cánh cửa đóng", new Vector3(0, 1.18f, -.016f), new Vector3(AmbulanceDoorClear, 2.36f, .075f),
                Mat("Glass"), shuttered, solid: true).GetComponent<Renderer>().enabled = false;
            AddFirePoint(parent, new Vector3(42.85f, .20f, centerZ - 2.34f), 90f);
            RecordDoor(portal, "KD-101 · Cửa chính mái đón xe", 1.60f, inReport: true);
        }

        private void AddAmbulanceDoorLeaf(Transform parent, float x, float z)
        {
            Box("Kính trên cánh trượt", new Vector3(x, 1.51f, z), new Vector3(.994f, 1.55f, .025f), Mat("FrostedGlass"), parent);
            Box("Tấm chân chống va đập", new Vector3(x, .34f, z), new Vector3(1.02f, .68f, .046f), Mat("MetalOld"), parent);
            foreach (float side in new[] { -.492f, .492f })
                Box("Đố dọc cánh cửa", new Vector3(x + side, 1.17f, z), new Vector3(.035f, 2.34f, .062f), Mat("Steel"), parent);
            Box("Tay kéo", new Vector3(x + .35f, 1.17f, z + .05f), new Vector3(.028f, .31f, .061f), Mat("Steel"), parent);
        }

        private void AddFirePoint(Transform parent, Vector3 at, float yaw)
        {
            var point = Group("Điểm đặt bình chữa cháy", parent, at);
            point.localRotation = Quaternion.Euler(0, yaw, 0);
            Box("Giá thép bắt tường", new Vector3(0, .87f, .022f), new Vector3(.21f, .34f, .035f), Mat("RedPaint"), point);
            PlaceBlenderModel("CTCC_PROP_FireExtinguisher", point, new Vector3(0, .75f, -.12f), 0f,
                pairRB: true, castShadows: false);
            InfrastructureSign("FirePoint", new Vector3(0, 1.65f, -.035f), Vector3.back, new Vector2(.48f, .15f), point);
        }

        private void AddInfrastructureDoorFrame(Transform parent, float width, float height, float depth)
        {
            foreach (int side in new[] { -1, 1 })
                Box("Đố cửa", new Vector3(side * (width * .5f + .025f), height * .5f, 0),
                    new Vector3(.05f, height, depth), Mat("Frame"), parent, solid: true, isStatic: true);
            Box("Đố ngang", new Vector3(0, height + .029f, 0), new Vector3(width + .10f, .058f, depth), Mat("Frame"),
                parent, solid: true, isStatic: true);
        }

        private void AddParkedDoorLeaf(Transform frame, float hingeX, float width, float height, bool isFireDoor = false)
        {
            var leaf = Group("Cánh mở sát jamb", frame, new Vector3(hingeX, 0, .09f));
            float thickness = isFireDoor ? .077f : .044f;
            float side = Mathf.Sign(hingeX);
            Surface("Cánh cửa", new Vector3(side * thickness * .5f, height * .5f, width * .5f), new Vector3(thickness, height, width),
                isFireDoor ? "MetalOld" : "WoodDoorR", isFireDoor ? "MetalPaint" : "WoodDoorB", solid: true, parent: leaf);
            Box("Tay đẩy", new Vector3(-side * .038f, 1.03f, width * .54f), new Vector3(.068f, .054f, isFireDoor ? width * .65f : .13f),
                Mat("Steel"), leaf);
            if (isFireDoor)
                Box("Tay co thủy lực", new Vector3(side * .015f, height - .13f, .17f), new Vector3(.115f, .062f, .30f), Mat("Steel"), leaf);
        }

        private void AddWardWC(Transform parent, string id, Vector3 entrance, float yaw, float width, float depth,
            float doorX = 0, bool existingFront = false)
        {
            var wc = Group(id, parent, entrance);
            wc.localRotation = Quaternion.Euler(0, yaw, 0);
            const float height = 2.58f;
            float half = width * .5f;
            Surface("Gạch chống trượt khu vệ sinh", new Vector3(0, -.055f, depth * .5f), new Vector3(width, .12f, depth),
                "FloorR", "FloorB", solid: true, tile: .23f, parent: wc);
            AddInteriorPartition(wc, "Vách hậu vệ sinh", 0f, height, true, depth, -half, half, solid: true);
            AddInteriorPartition(wc, "Vách trái vệ sinh", 0f, height, false, -half, 0, depth, solid: true);
            AddInteriorPartition(wc, "Vách phải vệ sinh", 0f, height, false, half, 0, depth, solid: true);
            if (!existingFront)
                AddInteriorPartition(wc, "Vách cửa vệ sinh", 0f, height, true, 0, -half, half, doorX, WcDoorClear, solid: true);
            Surface("Trần vệ sinh", new Vector3(0, height + .05f, depth * .5f), new Vector3(width, .10f, depth),
                "PlasterR", "PlasterB", solid: true, parent: wc);
            var frame = Group("Khung cửa vệ sinh", wc, Vector3.right * doorX);
            AddInfrastructureDoorFrame(frame, WcDoorClear, 2.20f, .18f);
            AddParkedDoorLeaf(frame, WcDoorClear * .5f, WcDoorClear, 2.12f);
            InfrastructureSign("WC", new Vector3(doorX, 2.36f, -.112f), Vector3.back, new Vector2(.66f, .21f), wc);
            PlaceBlenderModel("CTCC_PROP_WardToilet", wc, new Vector3(.16f, .005f, depth - .25f), 0f,
                pairRB: true, castShadows: false);
            PlaceBlenderModel("CTCC_LOC03_WardSink", wc, new Vector3(-half + .092f, .005f, .77f), -90f,
                pairRB: true, castShadows: false);
            Box("Tay vịn vệ sinh", new Vector3(half - .15f, .73f, depth - .52f), new Vector3(.043f, .044f, .55f), Mat("Steel"), wc);
            var drain = new Vector3(-.32f, .009f, depth - .59f);
            if (art && multiScene)
            {
                AddSlottedDrain(wc, "Phễu thu sàn · Song và vít", drain);
                PlaceWear(ZoneForTransform(wc).region.zoneId, id + " · Cặn quanh phễu", "Interior_DrainDeposit",
                    wc.TransformPoint(drain), Vector3.up, .49f, .58f, .76f, yaw, workingOpacity: .22f);
            }
            else
                Box("Phễu thu sàn", drain, new Vector3(.13f, .008f, .13f), Mat("Steel"), wc);
            if (existingFront)
                Lamp("Vệ sinh · đèn chụp opal", LightType.Point, new Vector3(.28f, height - .19f, depth * .55f), .73f, 3.1f,
                    new Color(.87f, .91f, .83f), wc);
            RecordDoor(frame, id, .80f);
        }

        private void AddWardEntrance(Transform parent, string id, float y, float z, float left, float right)
        {
            float center = (left + right) * .5f;
            AddInteriorPartition(parent, id + " · Vách hành lang", y, 3.60f, true, z, left, right, center, WardDoorClear, solid: true);
            if (!art) return;
            var frame = Group(id + " · Khung cửa buồng bệnh", parent, new Vector3(center, y, z));
            frame.localRotation = Quaternion.Euler(0, 180f, 0);
            AddInfrastructureDoorFrame(frame, WardDoorClear, 2.20f, .18f);
            AddParkedDoorLeaf(frame, WardDoorClear * .5f, WardDoorClear * .5f, 2.16f);
            AddParkedDoorLeaf(frame, -WardDoorClear * .5f, WardDoorClear * .5f, 2.16f);
            RecordDoor(frame, id + " · Cửa buồng bệnh", 1.20f);
        }

        private void AddBedGasRail(Transform parent, Vector3 at, float yaw)
        {
            var rail = Group("Ổ khí y tế · O₂ / hút", parent, at);
            rail.localRotation = Quaternion.Euler(0, yaw, 0);
            Surface("Máng thép đầu giường", new Vector3(0, .025f, .039f), new Vector3(.69f, .15f, .076f),
                "MetalOld", "MetalPaint", parent: rail);
            Box("Đầu nối oxy", new Vector3(-.17f, .017f, .096f), new Vector3(.088f, .087f, .04f), Mat("GreenOxygen"), rail);
            Box("Đầu nối hút", new Vector3(.17f, .017f, .096f), new Vector3(.088f, .087f, .04f), Mat("EnamelBlue"), rail);
            InfrastructureSign("Gas", new Vector3(0, .106f, .084f), Vector3.forward, new Vector2(.29f, .085f), rail);
        }

        private void FurnishMeasuredWard(Transform perm, Transform reported, string id, float y, Rect room, float minPerBed = 6f)
        {
            var ward = Group(id + " · Kit 4 giường", perm);
            var family = Group(id + " · Đồ người nhà (B)", reported);
            float near = room.yMin + 1.18f;
            float far = room.yMax - 1.16f;
            for (int side = 0; side < 2; side++)
            {
                float headX = side == 0 ? room.xMin : room.xMax;
                float intoRoom = side == 0 ? 1f : -1f;
                float bedYaw = side == 0 ? -90f : 90f;
                for (int row = 0; row < 2; row++)
                {
                    float z = row == 0 ? near : far;
                    var bed = new Vector3(headX + intoRoom * 1.13f, y, z);
                    if (row == 0 && side == 0)
                    {
                        staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_Ward102Bed", "Frame", ward, bed, bedYaw,
                            castShadows: false));
                        PlaceBlenderPart("CTCC_PROP_Ward102Bed", "Mattress", ward, bed, bedYaw, castShadows: false);
                        AddWardTextiles(family, bed, bedYaw, tucked: Mathf.RoundToInt(room.xMin + y) % 2 == 0);
                    }
                    else
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_WardBed", ward, bed, bedYaw,
                            pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_BedsideCabinet", ward,
                        new Vector3(headX + intoRoom * .31f, y, z + (row == 0 ? .78f : -.78f)), bedYaw,
                        pairRB: true, castShadows: false));
                    AddBedGasRail(ward, new Vector3(headX + intoRoom * .015f, y + 1.42f, z), -bedYaw);
                    InfrastructureSign("Bed" + (2 * side + row + 1), bed + new Vector3(intoRoom * 1.01f, .73f, 0),
                        Vector3.right * intoRoom, new Vector2(.21f, .066f), ward);
                }
                Vector3 railAt = new Vector3(headX + (side == 0 ? 2.04f : -.14f), y + 2.74f, (near + far) * .5f);
                PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainTrack", ward, railAt, 0f, scale: new Vector3(.80f, 1f, 1f));
                PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainCloth", ward, railAt, 0f, scale: new Vector3(.29f, 1f, .85f));
            }
            var familyAt = new Vector3(room.xMin + .55f, y, (near + far) * .5f);
            PlaceBlenderModel("CTCC_LOC03_WardStool", ward, familyAt, 8f, pairRB: true, castShadows: false);
            PlaceBlenderModel("CTCC_PROP_PatientBag", family, familyAt + new Vector3(.44f, 0, .24f), -20f,
                pairRB: false, castShadows: false);
            InfrastructureSign("Family", new Vector3(room.xMin + .015f, y + 1.10f, familyAt.z), Vector3.right, new Vector2(.40f, .13f), ward);
            PlaceBlenderModel("CTCC_ENV_FluorescentFixture", ward, new Vector3(room.center.x, y + 3.42f, room.center.y),
                0f, pairRB: true, castShadows: false);
            Lamp(id + " · Ánh đèn máng giường", LightType.Point, new Vector3(room.center.x, y + 3.24f, room.center.y),
                2.05f, 5.0f, new Color(.96f, .97f, .93f), reported);
            RecordWardArea(ward, id, new Vector3(room.xMin + .51f, y + .38f, room.center.y + .22f), minPerBed);
        }
    }
}
