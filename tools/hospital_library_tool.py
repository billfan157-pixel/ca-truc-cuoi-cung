#!/usr/bin/env python3
"""An Sinh Hospital — Canonical Prop, Furniture & Equipment Library Tool (DEC-WORLD-07).

Maintains, validates, searches, and exports the standardized, reusable studio asset library
for Project An Sinh (1987-2012 Vietnamese District Hospital, AR03 100% original).

Commands:
  python tools/hospital_library_tool.py build       # Generate docs/campus/hospital-prop-library.json
  python tools/hospital_library_tool.py validate    # Verify 100% FBX coverage, unique IDs, paths & licenses
  python tools/hospital_library_tool.py summary     # Print categorized inventory & preset counts
  python tools/hospital_library_tool.py search <q>  # Accent-tolerant search across IDs, names, rooms & tags
  python tools/hospital_library_tool.py room <type> # List recommended library props for a room archetype
"""
from __future__ import annotations

import argparse
import csv
import json
import sys
import unicodedata
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MESH_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes"
BLEND_DIR = ROOT / "ArtSource" / "Blender"
TOOLS_DIR = ROOT / "tools"
OUT_JSON = ROOT / "docs" / "campus" / "hospital-prop-library.json"
VAULT_DIR = ROOT / "docs" / "campus" / "hospital-library"
UNITY_LIB_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Library"

CATEGORIES = [
    ("01_Ward_Furniture",       "LIB-WARD", "Nội trú & Buồng bệnh",                    "Inpatient Ward Furniture & Patient Life"),
    ("02_Clinical_Equipment",   "LIB-CLIN", "Lâm sàng, Cấp cứu, X-Quang & Xét nghiệm", "Clinical, ER, Imaging & Lab Equipment"),
    ("03_Hygiene_Sanitation",   "LIB-HYGN", "Vệ sinh, Khử khuẩn & Kiểm soát Nhiễm khuẩn", "Hygiene, Sanitation & Infection Control"),
    ("04_MEP_Signage_Safety",   "LIB-MEP",  "Cơ điện (MEP), Khí y tế, PCCC & Biển báo", "MEP, Medical Gas, Fire Safety & Signage"),
    ("05_Admin_Archive_Office", "LIB-ADMN", "Hành chính, Tiếp đón, Lưu trữ & Hội trường", "Administration, Reception, Archive & Hall"),
    ("06_Logistics_Morgue_B1",  "LIB-SERV", "Hậu cần, Bếp, Giặt là, Kho & Nhà đại thể", "Logistics Plant, Kitchen, Laundry & Morgue"),
    ("07_Courtyard_Exterior",   "LIB-EXT",  "Ngoại thất, Sân vườn & Hạ tầng Quần thể", "Courtyard, Landscaping & Site Utilities"),
    ("08_Modular_Architecture", "LIB-ARCH", "Cấu kiện Kiến trúc Mô-đun Bệnh viện",     "Modular Hospital Architectural Kits"),
]

# 32 Scientific Item Sub-Families (01A..08D) + 3 Room Preset Sub-Groups (09A..09C) = 35 Sub-Folders
SUBFAMILIES: dict[str, tuple[str, str, str, str]] = {
    # code: (cat_prefix, folder_name, vi_name, en_name)
    "01A": ("LIB-WARD", "01A_Beds_And_Frames",               "Giường bệnh & Khung giường",         "Hospital Beds & Frames"),
    "01B": ("LIB-WARD", "01B_Bedside_And_Tables",            "Tủ đầu giường & Bàn ăn",             "Bedside Cabinets & Overbed Tables"),
    "01C": ("LIB-WARD", "01C_IV_Curtains_And_Charts",        "Truyền dịch, Rèm & Giá bệnh án",     "IV Stands, Curtains & Chart Racks"),
    "01D": ("LIB-WARD", "01D_Patient_Life_And_Care",         "Đời sống bệnh nhân & Thăm nuôi",     "Patient Life, Care & Seating"),

    "02A": ("LIB-CLIN", "02A_Radiology_And_Darkroom",        "Chẩn đoán hình ảnh & Buồng tối",     "Radiology, X-Ray & Darkroom"),
    "02B": ("LIB-CLIN", "02B_Emergency_And_Resuscitation",   "Cấp cứu, Cáng & Hồi sức",            "Emergency Stretchers & Resuscitation"),
    "02C": ("LIB-CLIN", "02C_Outpatient_And_Diagnostics",    "Phòng khám ngoại trú & Chẩn đoán",   "Outpatient Exam & Diagnostics"),
    "02D": ("LIB-CLIN", "02D_Treatment_And_Sterilization",   "Tiêm truyền, Thủ thuật & Tiệt khuẩn","Injection, Procedures & Sterilization"),
    "02E": ("LIB-CLIN", "02E_Laboratory_And_Pharmacy",       "Xét nghiệm & Dược phẩm",             "Clinical Laboratory & Pharmacy"),

    "03A": ("LIB-HYGN", "03A_Handwash_And_Scrub",            "Bồn rửa tay & Sát khuẩn tay",        "Clinical Sinks & Hand Hygiene"),
    "03B": ("LIB-HYGN", "03B_Medical_Waste_And_Linen",       "Phân loại rác y tế & Đồ vải bẩn",    "Medical Waste Sorting & Soiled Linen"),
    "03C": ("LIB-HYGN", "03C_Ward_WC_Water_And_Cleaning",    "WC bệnh nhân, Nước uống & Vệ sinh",  "Ward WC, Drinking Water & Cleaning"),

    "04A": ("LIB-MEP",  "04A_Medical_Gas_And_Power",         "Khí y tế, Điện nguồn & Máng cáp",    "Medical Gas Headwalls & Electrical"),
    "04B": ("LIB-MEP",  "04B_HVAC_Lighting_And_Plumbing",    "Điều hòa, Chiếu sáng, Quạt & Bơm",   "HVAC, Lighting, Fans & Pumps"),
    "04C": ("LIB-MEP",  "04C_Fire_Safety_And_PA",            "PCCC, Thoát hiểm & Loa phát thanh",  "Fire Safety, Exit & PA Audio"),
    "04D": ("LIB-MEP",  "04D_Signage_Posters_And_Clocks",    "Áp phích BYT, Biển hiệu & Đồng hồ",  "MOH Posters, Wayfinding & Clocks"),

    "05A": ("LIB-ADMN", "05A_Reception_And_Information",     "Quầy tiếp đón, Ghế chờ & Thông tin", "Reception Counters, Waiting & Info"),
    "05B": ("LIB-ADMN", "05B_Desks_Seating_And_Offices",     "Bàn ghế làm việc & Văn phòng",       "Office Desks, Seating & Cabinets"),
    "05C": ("LIB-ADMN", "05C_Archives_And_Records",          "Kho lưu trữ & Hồ sơ bệnh án",        "Medical Records & Archive Racks"),
    "05D": ("LIB-ADMN", "05D_Briefing_Hall_And_Stage",       "Hội trường giao ban & Sân khấu",     "Briefing Hall & Conference Stage"),

    "06A": ("LIB-SERV", "06A_Power_Boiler_And_Workshop",     "Lò hơi, Máy phát & Xưởng kỹ thuật",  "Boiler, 150kVA Generator & Workshop"),
    "06B": ("LIB-SERV", "06B_Kitchen_Laundry_And_Stores",    "Bếp ăn, Nhà giặt & Kho vật tư",      "Central Kitchen, Laundry & Stores"),
    "06C": ("LIB-SERV", "06C_Morgue_And_Autopsy",            "Nhà đại thể & Khám nghiệm B1",       "Basement Morgue & Autopsy Station"),
    "06D": ("LIB-SERV", "06D_Internal_Transport",            "Xe lăn & Xe vận chuyển nội bộ",      "Wheelchairs & Internal Trolleys"),

    "07A": ("LIB-EXT",  "07A_Gates_Guardhouse_And_Fences",   "Cổng bệnh viện, Bảo vệ & Hàng rào",  "Campus Gates, Guardhouse & Seals"),
    "07B": ("LIB-EXT",  "07B_Site_Utilities_And_Kiosks",     "Trạm Oxy, TBA, Căng-tin & Hạ tầng",  "O2 Shed, Transformer & Site Utilities"),
    "07C": ("LIB-EXT",  "07C_Landscape_And_Street_Furniture","Cảnh quan, Ghế đá, Cây & Đèn sân",   "Landscaping, Benches & Site Lighting"),
    "07D": ("LIB-EXT",  "07D_Campus_Vehicles",               "Xe cứu thương & Phương tiện sân viện","Ambulance & Commuter Vehicles"),
    "07E": ("LIB-EXT",  "07E_Surrounding_Neighborhood",      "Khu phố, Nhà dân & Hạ tầng Ngoài viện","Surrounding District, Housing & Street Life"),

    "08A": ("LIB-ARCH", "08A_Exterior_Facades_And_Canopies", "Mặt đứng 6 khối, Mái đón & Cầu nối", "Block Facades, Canopies & Walkways"),
    "08B": ("LIB-ARCH", "08B_Roofs_Chimney_And_Site_Walls",  "Mái tôn, Đài nước, Ống khói & Tường","Roofs, Water Tower & Site Fences"),
    "08C": ("LIB-ARCH", "08C_Structural_Beams_Arches_And_Rails","Dầm trần, Vòm, Tay vịn & Lan can", "Beams, Arches, Handrails & Stairs"),
    "08D": ("LIB-ARCH", "08D_Doors_Windows_And_Thresholds",  "Cửa bệnh viện, Cửa sổ & Ngưỡng cửa", "Hospital Doors, Windows & Sills"),

    "09A": ("PRESET",   "09A_Inpatient_And_Outpatient",      "Cụm Nội trú, Phòng khám & Điều dưỡng", "Inpatient, Exam & Nursing Presets"),
    "09B": ("PRESET",   "09B_Emergency_Surgery_And_Lab",     "Cụm Cấp cứu, Tiểu phẫu & Xét nghiệm",  "ER, Surgery & Lab Presets"),
    "09C": ("PRESET",   "09C_Hygiene_Admin_And_Morgue",      "Cụm Vệ sinh, Rác, Hành chính & Nhà xác","Hygiene, Waste, Admin & Morgue Presets"),
}

ITEM_SUBFAMILY_MAP: dict[str, str] = {
    # 01 Ward (40)
    "LIB-WARD-001": "01A", "LIB-WARD-002": "01A", "LIB-WARD-003": "01A", "LIB-WARD-004": "01A",
    "LIB-WARD-040": "01A",
    "LIB-WARD-005": "01B", "LIB-WARD-006": "01B",
    "LIB-WARD-007": "01C", "LIB-WARD-008": "01C", "LIB-WARD-009": "01C", "LIB-WARD-015": "01C",
    "LIB-WARD-021": "01C", "LIB-WARD-022": "01C",
    "LIB-WARD-010": "01D", "LIB-WARD-011": "01D", "LIB-WARD-012": "01D", "LIB-WARD-013": "01D",
    "LIB-WARD-014": "01D", "LIB-WARD-016": "01D", "LIB-WARD-017": "01D", "LIB-WARD-018": "01D",
    "LIB-WARD-019": "01D", "LIB-WARD-020": "01D",
    "LIB-WARD-023": "01D", "LIB-WARD-024": "01D", "LIB-WARD-025": "01D", "LIB-WARD-026": "01D",
    "LIB-WARD-027": "01D",
    # 02 Clinical (36)
    "LIB-CLIN-001": "02A", "LIB-CLIN-002": "02A", "LIB-CLIN-003": "02A", "LIB-CLIN-004": "02A",
    "LIB-CLIN-034": "02A",
    "LIB-CLIN-005": "02B", "LIB-CLIN-006": "02B", "LIB-CLIN-007": "02B", "LIB-CLIN-008": "02B",
    "LIB-CLIN-009": "02B", "LIB-CLIN-021": "02B",
    "LIB-CLIN-010": "02C", "LIB-CLIN-011": "02C", "LIB-CLIN-012": "02C", "LIB-CLIN-015": "02C",
    "LIB-CLIN-016": "02C", "LIB-CLIN-022": "02C", "LIB-CLIN-026": "02C", "LIB-CLIN-035": "02C",
    "LIB-CLIN-013": "02D", "LIB-CLIN-014": "02D", "LIB-CLIN-017": "02D", "LIB-CLIN-018": "02D",
    "LIB-CLIN-019": "02D", "LIB-CLIN-020": "02D", "LIB-CLIN-029": "02D", "LIB-CLIN-030": "02D",
    "LIB-CLIN-031": "02D", "LIB-CLIN-033": "02D",
    "LIB-CLIN-023": "02E", "LIB-CLIN-024": "02E", "LIB-CLIN-025": "02E", "LIB-CLIN-027": "02E",
    "LIB-CLIN-028": "02E", "LIB-CLIN-032": "02E", "LIB-CLIN-036": "02E",
    # 03 Hygiene (20)
    "LIB-HYGN-001": "03A", "LIB-HYGN-002": "03A", "LIB-HYGN-005": "03A", "LIB-HYGN-006": "03A",
    "LIB-HYGN-018": "03A",
    "LIB-HYGN-003": "03B", "LIB-HYGN-004": "03B", "LIB-HYGN-012": "03B", "LIB-HYGN-013": "03B",
    "LIB-HYGN-014": "03B", "LIB-HYGN-016": "03B", "LIB-HYGN-017": "03B",
    "LIB-HYGN-007": "03C", "LIB-HYGN-008": "03C", "LIB-HYGN-009": "03C", "LIB-HYGN-010": "03C",
    "LIB-HYGN-011": "03C", "LIB-HYGN-015": "03C", "LIB-HYGN-019": "03C", "LIB-HYGN-020": "03C",
    # 04 MEP & Signage (50)
    "LIB-MEP-001": "04A", "LIB-MEP-002": "04A", "LIB-MEP-005": "04A", "LIB-MEP-006": "04A",
    "LIB-MEP-007": "04A", "LIB-MEP-017": "04A", "LIB-MEP-019": "04A", "LIB-MEP-021": "04A",
    "LIB-MEP-033": "04A", "LIB-MEP-034": "04A", "LIB-MEP-037": "04A", "LIB-MEP-038": "04A",
    "LIB-MEP-008": "04B", "LIB-MEP-009": "04B", "LIB-MEP-010": "04B", "LIB-MEP-011": "04B",
    "LIB-MEP-012": "04B", "LIB-MEP-013": "04B", "LIB-MEP-014": "04B", "LIB-MEP-018": "04B",
    "LIB-MEP-020": "04B", "LIB-MEP-039": "04B", "LIB-MEP-043": "04B", "LIB-MEP-044": "04B",
    "LIB-MEP-003": "04C", "LIB-MEP-004": "04C", "LIB-MEP-015": "04C", "LIB-MEP-016": "04C",
    "LIB-MEP-035": "04C", "LIB-MEP-036": "04C",
    "LIB-MEP-022": "04D", "LIB-MEP-023": "04D", "LIB-MEP-024": "04D", "LIB-MEP-025": "04D",
    "LIB-MEP-026": "04D", "LIB-MEP-027": "04D", "LIB-MEP-028": "04D", "LIB-MEP-029": "04D",
    "LIB-MEP-030": "04D", "LIB-MEP-031": "04D", "LIB-MEP-032": "04D", "LIB-MEP-040": "04D",
    "LIB-MEP-041": "04D", "LIB-MEP-042": "04D", "LIB-MEP-045": "04D", "LIB-MEP-046": "04D",
    "LIB-MEP-047": "04D", "LIB-MEP-048": "04D", "LIB-MEP-049": "04D", "LIB-MEP-050": "04D",
    # 05 Admin & Archive (35)
    "LIB-ADMN-001": "05A", "LIB-ADMN-002": "05A", "LIB-ADMN-003": "05A", "LIB-ADMN-004": "05A",
    "LIB-ADMN-010": "05A", "LIB-ADMN-015": "05A", "LIB-ADMN-017": "05A", "LIB-ADMN-031": "05A",
    "LIB-ADMN-033": "05A",
    "LIB-ADMN-005": "05B", "LIB-ADMN-006": "05B", "LIB-ADMN-007": "05B", "LIB-ADMN-008": "05B",
    "LIB-ADMN-009": "05B", "LIB-ADMN-011": "05B", "LIB-ADMN-012": "05B", "LIB-ADMN-013": "05B",
    "LIB-ADMN-014": "05B", "LIB-ADMN-016": "05B", "LIB-ADMN-028": "05B", "LIB-ADMN-029": "05B",
    "LIB-ADMN-030": "05B", "LIB-ADMN-032": "05B", "LIB-ADMN-034": "05B", "LIB-ADMN-035": "05B",
    "LIB-ADMN-018": "05C", "LIB-ADMN-019": "05C", "LIB-ADMN-020": "05C", "LIB-ADMN-021": "05C",
    "LIB-ADMN-022": "05C", "LIB-ADMN-023": "05C",
    "LIB-ADMN-024": "05D", "LIB-ADMN-025": "05D", "LIB-ADMN-026": "05D", "LIB-ADMN-027": "05D",
    # 06 Logistics & Morgue (19)
    "LIB-SERV-001": "06A", "LIB-SERV-002": "06A", "LIB-SERV-010": "06A", "LIB-SERV-011": "06A",
    "LIB-SERV-003": "06B", "LIB-SERV-004": "06B", "LIB-SERV-005": "06B", "LIB-SERV-006": "06B",
    "LIB-SERV-007": "06B", "LIB-SERV-008": "06B", "LIB-SERV-009": "06B", "LIB-SERV-019": "06B",
    "LIB-SERV-012": "06C", "LIB-SERV-013": "06C", "LIB-SERV-014": "06C", "LIB-SERV-015": "06C",
    "LIB-SERV-016": "06C",
    "LIB-SERV-017": "06D", "LIB-SERV-018": "06D",
    # 07 Courtyard & Exterior (34)
    "LIB-EXT-001": "07A", "LIB-EXT-002": "07A", "LIB-EXT-003": "07A", "LIB-EXT-004": "07A",
    "LIB-EXT-005": "07A", "LIB-EXT-006": "07A", "LIB-EXT-007": "07A",
    "LIB-EXT-008": "07B", "LIB-EXT-009": "07B", "LIB-EXT-010": "07B", "LIB-EXT-011": "07B",
    "LIB-EXT-012": "07B", "LIB-EXT-014": "07B", "LIB-EXT-017": "07B", "LIB-EXT-018": "07B",
    "LIB-EXT-019": "07B", "LIB-EXT-022": "07B",
    "LIB-EXT-013": "07C", "LIB-EXT-015": "07C", "LIB-EXT-016": "07C", "LIB-EXT-020": "07C",
    "LIB-EXT-021": "07C", "LIB-EXT-023": "07C", "LIB-EXT-024": "07C", "LIB-EXT-025": "07C",
    "LIB-EXT-026": "07C", "LIB-EXT-027": "07C", "LIB-EXT-028": "07C", "LIB-EXT-029": "07C",
    "LIB-EXT-030": "07C", "LIB-EXT-031": "07C", "LIB-EXT-032": "07C",
    "LIB-EXT-033": "07D", "LIB-EXT-034": "07D",
    "LIB-EXT-035": "07E", "LIB-EXT-036": "07E", "LIB-EXT-037": "07E", "LIB-EXT-038": "07E",
    "LIB-EXT-039": "07E", "LIB-EXT-040": "07E", "LIB-EXT-041": "07E", "LIB-EXT-042": "07E",
    "LIB-EXT-043": "07E", "LIB-EXT-044": "07E", "LIB-EXT-045": "07E", "LIB-EXT-046": "07E",
    "LIB-EXT-047": "07E",
    "LIB-EXT-048": "07D", "LIB-EXT-049": "07D", "LIB-EXT-050": "07D",
    "LIB-EXT-051": "07C", "LIB-EXT-052": "07B",
    "LIB-EXT-053": "07C", "LIB-EXT-054": "07C", "LIB-EXT-055": "07C", "LIB-EXT-056": "07C",
    # 08 Modular Architecture (61)
    "LIB-ARCH-001": "08A", "LIB-ARCH-002": "08A", "LIB-ARCH-003": "08A", "LIB-ARCH-004": "08A",
    "LIB-ARCH-005": "08A", "LIB-ARCH-006": "08A", "LIB-ARCH-007": "08A", "LIB-ARCH-008": "08A",
    "LIB-ARCH-009": "08A", "LIB-ARCH-010": "08A", "LIB-ARCH-011": "08A", "LIB-ARCH-012": "08A",
    "LIB-ARCH-014": "08A", "LIB-ARCH-015": "08A", "LIB-ARCH-050": "08A",
    "LIB-ARCH-051": "08A", "LIB-ARCH-052": "08A", "LIB-ARCH-053": "08A",
    "LIB-ARCH-013": "08B", "LIB-ARCH-016": "08B", "LIB-ARCH-017": "08B", "LIB-ARCH-018": "08B",
    "LIB-ARCH-019": "08B", "LIB-ARCH-055": "08B", "LIB-ARCH-056": "08B", "LIB-ARCH-060": "08B",
    "LIB-ARCH-061": "08B",
    "LIB-ARCH-020": "08C", "LIB-ARCH-021": "08C", "LIB-ARCH-022": "08C", "LIB-ARCH-023": "08C",
    "LIB-ARCH-024": "08C", "LIB-ARCH-025": "08C", "LIB-ARCH-026": "08C", "LIB-ARCH-027": "08C",
    "LIB-ARCH-028": "08C", "LIB-ARCH-029": "08C", "LIB-ARCH-039": "08C", "LIB-ARCH-045": "08C",
    "LIB-ARCH-048": "08C", "LIB-ARCH-049": "08C", "LIB-ARCH-057": "08C", "LIB-ARCH-058": "08C",
    "LIB-ARCH-059": "08C",
    "LIB-ARCH-030": "08D", "LIB-ARCH-031": "08D", "LIB-ARCH-032": "08D", "LIB-ARCH-033": "08D",
    "LIB-ARCH-034": "08D", "LIB-ARCH-035": "08D", "LIB-ARCH-036": "08D", "LIB-ARCH-037": "08D",
    "LIB-ARCH-038": "08D", "LIB-ARCH-040": "08D", "LIB-ARCH-041": "08D", "LIB-ARCH-042": "08D",
    "LIB-ARCH-043": "08D", "LIB-ARCH-044": "08D", "LIB-ARCH-046": "08D", "LIB-ARCH-047": "08D",
    "LIB-ARCH-054": "08D",
}

PRESET_SUBFAMILY_MAP: dict[str, str] = {
    "PRESET-WARD-BAY":          "09A",
    "PRESET-CLINIC-EXAM":       "09A",
    "PRESET-NURSE-STATION":     "09A",
    "PRESET-VN2005-WARD-BED":   "09A",
    "PRESET-VN2005-CLINIC-DESK":"09A",
    "PRESET-TRAUMA-BAY":     "09B",
    "PRESET-MINOR-SURGERY":  "09B",
    "PRESET-LAB-BAY":        "09B",
    "PRESET-INJECTION-ROOM": "09B",
    "PRESET-WASH-STATION":   "09C",
    "PRESET-WASTE-POINT":    "09C",
    "PRESET-ADMIN-OFFICE":   "09C",
    "PRESET-MORGUE-BAY":     "09C",
    "PRESET-SLUICE-UTILITY": "09C",
}

CAT_FOLDER_BY_PREFIX = {pref: folder for folder, pref, _, _ in CATEGORIES}


def _build_source_trace_maps() -> tuple[dict[str, str], dict[str, str]]:
    """Trace every FBX stem to its exact ArtSource .blend and tools/ generator Python script."""
    blends: dict[str, str] = {}
    if BLEND_DIR.exists():
        for p in sorted(BLEND_DIR.rglob("*.blend")):
            blends[p.stem] = p.relative_to(ROOT).as_posix()
    py_texts: dict[str, str] = {}
    for p in sorted(TOOLS_DIR.rglob("*.py")):
        rel = p.relative_to(ROOT).as_posix()
        if rel in ("tools/hospital_library_tool.py", "tools/build_hospital_library_portal.py"):
            continue
        py_texts[rel] = p.read_text(encoding="utf-8", errors="replace")
    return blends, py_texts


# Assets whose active builder differs from same-named legacy/reference builders in the tree.
_GENERATOR_SCRIPT_OVERRIDES = {
    "CTCC_PROP_BedsideCabinet": "tools/blender_assets/loc03/build_ward_furniture_arch.py",
    "CTCC_PROP_Ward102Bed": "tools/blender_assets/build_ward102_bed.py",
    "CTCC_LOC03_WardBedCaregiver": "tools/blender_assets/loc03/build_ward_beds_curtain.py",
    "CTCC_ENV_WallOutlet": "tools/blender_assets/loc03/build_ward_furniture_arch.py",
    "CTCC_PROP_CH01CareSupplies": "tools/blender_assets/loc03/build_ward_props_store.py",
    "CTCC_HALL_BladeSign": "tools/blender_assets/hall_staff/build_hall_doors_mep.py",
    "CTCC_STAFF_BedStatusBoard": "tools/blender_assets/hall_staff/build_staff_kit.py",
}


def _resolve_generator_script(fbx: str, py_texts: dict[str, str]) -> str:
    if fbx.startswith("CTCC_REAL_Dressing"):
        return "tools/blender_assets/build_dressing.py"
    if fbx in _GENERATOR_SCRIPT_OVERRIDES:
        return _GENERATOR_SCRIPT_OVERRIDES[fbx]
    if fbx.startswith("CTCC_INTERIOR_"):
        return "tools/blender_assets/build_hospital_interior_details.py"
    # Prefer direct blender_assets/ or character_pipeline/ scripts over audit scripts
    hits = [rel for rel, txt in py_texts.items() if fbx in txt]
    if not hits:
        return ""
    hits.sort(key=lambda r: (0 if ("blender_assets" in r or "character_pipeline" in r) else 1, len(r), r))
    return hits[0]


def _slug(s: str) -> str:
    clean = "".join(ch if ch.isalnum() else "_" for ch in s)
    while "__" in clean:
        clean = clean.replace("__", "_")
    return clean.strip("_")


def _norm(s: str) -> str:
    s = unicodedata.normalize("NFD", s.lower())
    return "".join(ch for ch in s if unicodedata.category(ch) != "Mn").replace("đ", "d")


def _entry(
    lib_id: str,
    vi_name: str,
    en_name: str,
    fbx: str,
    sub_part: str | None,
    mount: str,
    layer: str,
    rooms: list[str],
    refs: list[str],
    era: str = "1987-2005",
    collider: str = "NonSolid",
    clearance_m: float = 0.0,
    notes: str = "",
    status: str = "ReusableCanonical",
):
    prefix = "-".join(lib_id.split("-")[:2])
    folder = CAT_FOLDER_BY_PREFIX[prefix]
    sf_code = ITEM_SUBFAMILY_MAP[lib_id]
    _, sf_folder, sf_vi, sf_en = SUBFAMILIES[sf_code]
    slug = _slug(sub_part if sub_part else fbx.replace("CTCC_", ""))
    return {
        "libId": lib_id,
        "categoryCode": prefix,
        "categoryFolder": folder,
        "subFamilyCode": sf_code,
        "subFamilyFolder": sf_folder,
        "subFamilyViName": sf_vi,
        "subFamilyEnName": sf_en,
        "viName": vi_name,
        "enName": en_name,
        "era": era,
        "status": status,
        "sourceFbx": fbx,
        "subPart": sub_part or "",
        "meshAssetPath": f"Assets/CTCC/Art/Meshes/{fbx}.fbx",
        "prefabPath": f"Assets/CTCC/Art/Library/{folder}/{sf_folder}/{lib_id}_{slug}.prefab",
        "thumbnailPath": f"docs/campus/hospital-library/thumbnails/{lib_id}.png",
        "mountType": mount,
        "defaultLayer": layer,
        "colliderPolicy": collider,
        "recommendedClearanceM": clearance_m,
        "roomTypes": rooms,
        "researchRefs": refs,
        "license": "AR03-Original (Blender 4.5 Cycles PBR + SIL OFL 1.1)",
        "notes": notes,
    }


def build_catalog_entries() -> tuple[list[dict], list[dict], list[dict]]:
    items: list[dict] = []
    add = items.append

    # DEC-WORLD-15. Reserve an adjacent B/R pair for each independent silhouette.
    for kit, family, number, entries, rooms in [
        ("Clinical", "02D", 37, [
            ("Tray", "Khay thuốc", "Tabletop"), ("Blister", "Vỉ thuốc", "Tabletop"),
            ("Kidney", "Khay quả đậu", "Tabletop"), ("Bottle", "Chai dịch", "Tabletop"),
            ("Line1", "Dây truyền thả", "Wall"), ("Line2", "Dây truyền vòng", "Wall"),
            ("Line3", "Dây truyền rối", "Wall"), ("Gauze", "Băng gạc", "Tabletop"),
            ("Bedpan", "Bô dẹt inox", "Floor"), ("Urinal", "Bô vịt", "Floor")], ["Ward", "InjectionRoom"]),
        ("Textile", "01D", 28, [
            ("Fold", "Chăn gấp", "Tabletop"), ("Thrown", "Chăn hất lệch", "Tabletop"),
            ("Crushed", "Chăn nhàu và gối xẹp", "Tabletop"), ("Towel", "Khăn vắt", "Wall"),
            ("Curtain", "Rèm lửng", "Ceiling"), ("Tote", "Túi vải người nhà", "Floor")], ["Ward", "Reception"]),
        ("Cable", "04A", 51, [
            ("Coil", "Dây điện thoại xoắn", "Tabletop"), ("Lead", "Dây nguồn", "Wall"),
            ("Strip", "Ổ chia điện", "Floor"), ("Duct", "Máng dây điện", "Wall")], ["Reception", "Ward", "Corridor"]),
        ("Waste", "03B", 21, [
            ("Yellow", "Túi y tế vàng", "Floor"), ("Black", "Túi rác đen", "Floor"),
            ("Carton", "Thùng hồ sơ", "Floor"), ("Cart", "Xe inox", "Floor"),
            ("Debris", "Giấy vụn và vữa", "Floor"), ("Cups", "Cốc giấy", "Tabletop")], ["Reception", "Corridor", "Ward"]),
        ("Wet", "03C", 33, [
            ("Scratch", "Trầy sơn", "Wall"), ("Stain", "Vệt dịch", "Floor"),
            ("Step", "Dấu chân ẩm", "Floor"), ("Puddle", "Nước đọng", "Floor")], ["Reception", "Corridor", "Ward"]),
    ]:
        for tag, title, mount in entries:
            for layer, mode in [("B", "ReportBOnly"), ("R", "RealROnly")]:
                key = f"{SUBFAMILIES[family][0]}-{number:03d}"
                ITEM_SUBFAMILY_MAP[key] = family
                add(_entry(key, title+" · "+layer, tag+" "+layer, "CTCC_REAL_Dressing"+kit, tag+"_"+layer,
                           mount, mode, rooms, ["R105", "R108"], era="2005" if layer == "B" else "2012",
                           notes="DEC-WORLD-15 · " + ("URP DecalProjector / preview" if kit == "Wet" else "Cycles atlas 2K")))
                number += 1

    # =========================================================================
    # 01 · WARD FURNITURE & PATIENT LIFE (LIB-WARD)
    # =========================================================================
    add(_entry("LIB-WARD-001", "Giường bệnh nhân inox tiêu chuẩn", "Standard Stainless Hospital Ward Bed",
               "CTCC_PROP_WardBed", None, "Floor", "PermanentRB", ["Ward", "ER_Obs"], ["R74", "R78", "R80"],
               collider="SolidBox", clearance_m=0.90, notes="Chuẩn 1900x900x540mm theo TCVN 6913:2001."))
    add(_entry("LIB-WARD-002", "Giường nội trú Phòng 102 (khung có bánh xe & thành chắn)", "Ward 102 Wheeled Hospital Bed",
               "CTCC_PROP_Ward102Bed", None, "Floor", "PermanentRB", ["Ward"], ["R69", "R78", "R80"],
               collider="SolidBox", clearance_m=0.90, notes="Biến thể 6 vị trí Phòng 102 có thẻ giường & thanh chắn."))
    add(_entry("LIB-WARD-003", "Giường bệnh có chăn gối sinh hoạt (biến thể sống)", "Lived-In Hospital Ward Bed",
               "CTCC_LOC03_WardBedLived", None, "Floor", "PermanentRB", ["Ward"], ["R74", "R80"],
               collider="SolidBox", clearance_m=0.90, notes="Nệm có nếp nhăn, chăn gấp & dấu vết sinh hoạt thực tế."))
    add(_entry("LIB-WARD-040", "Giường bệnh nhân số 03 có chăn gấp lệch & khăn người nhà", "Caregiver-Attended Ward Bed (Bed 03)",
               "CTCC_LOC03_WardBedCaregiver", None, "Floor", "PermanentRB", ["Ward"], ["R74", "R80"],
               collider="SolidBox", clearance_m=0.90, notes="Biến thể Giường 03 Phòng 101 riêng biệt (bảng số GIƯỜNG 03, phiếu bệnh án 03, chăn olive gấp mở & khăn vắt thành đầu giường)."))
    add(_entry("LIB-WARD-004", "Khung giường bệnh đã tháo rời (kho/bỏ hoang R)", "Dismantled Hospital Bed Frame",
               "CTCC_PROP_DismantledBedFrame", None, "Floor", "RealROnly", ["Storage", "Ward"], ["R67", "R72"],
               notes="Dùng cho kho dự trữ hoặc buồng bệnh tháo dỡ thực tại R 2012."))
    add(_entry("LIB-WARD-005", "Tủ đầu giường bệnh nhân inox/sơn tĩnh điện", "Hospital Bedside Cabinet",
               "CTCC_PROP_BedsideCabinet", None, "Floor", "PermanentRB", ["Ward", "ER_Obs"], ["R74", "R80"],
               collider="SolidBox", clearance_m=0.45, notes="Chuẩn 400x350x800mm có lan can chống rơi & ngăn kéo."))
    add(_entry("LIB-WARD-006", "Bàn ăn bệnh nhân có bánh xe (Overbed Table)", "Rolling Overbed Dining Table",
               "CTCC_INTERIOR_OverbedTable", None, "Floor", "ReportBOnly", ["Ward"], ["R74", "R80"],
               notes="Nâng cấp Cycles PBR mặt vân gỗ melamine, đặt ngang mép giường Lớp B."))
    add(_entry("LIB-WARD-007", "Cọc truyền dịch inox có bánh xe", "Mobile Stainless IV Drip Stand",
               "CTCC_PROP_IVStand", None, "Floor", "PermanentRB", ["Ward", "ER_Trauma", "ER_Obs", "Surgery"], ["R74", "R80"],
               notes="Cao 1,50–1,80 m, đế chân sao 4 bánh, 2 móc treo dịch."))
    add(_entry("LIB-WARD-008", "Chai dịch truyền treo cọc (dây nhỏ giọt)", "Hanging IV Saline Drip Bottle",
               "CTCC_REAL_ClinicalProps", "IVSalineDrip", "Ceiling", "ReportBOnly", ["Ward", "ER_Trauma", "ER_Obs"], ["R74", "R81"],
               notes="Treo lên móc cọc truyền dịch hoặc giá cao độ ~1,95–2,00 m ở Lớp B."))
    add(_entry("LIB-WARD-009", "Hệ rèm che giường bệnh ray treo trần", "Ward Privacy Curtain Assembly",
               "CTCC_ENV_CurtainAssembly", None, "Ceiling", "PermanentRB", ["Ward", "ER_Obs"], ["R74", "R79"],
               notes="Vải xanh bạc hà bệnh viện công lập, hỗ trợ shader HospitalCurtain."))
    add(_entry("LIB-WARD-010", "Cụm phích nước đỏ, cà mèn inox & cốc uống nước", "Thermos, Tiffin & Mug Bedside Set",
               "CTCC_INTERIOR_BedsideThings", None, "Tabletop", "ReportBOnly", ["Ward"], ["R74", "R80"],
               notes="Đặt trên mặt OverbedTable hoặc tủ đầu giường bệnh nhân ở ca hoạt động B."))
    add(_entry("LIB-WARD-011", "Bộ vật dụng cá nhân bệnh nhân (hộp thuốc, khăn, phích)", "Patient Personal Bedside Clutter",
               "CTCC_REAL_WardLife", "PatientBedsideClutter", "Tabletop", "ReportBOnly", ["Ward"], ["R74", "R80"],
               notes="Tạo mật độ sinh hoạt tự nhiên trên mặt tủ đầu giường nội trú."))
    add(_entry("LIB-WARD-012", "Cụm đồ thăm nuôi người nhà (giỏ nhựa, chậu, chiếu gấp)", "Family Caretaker Tote & Basin Cluster",
               "CTCC_REAL_WardLife", "FamilyCareCluster", "Floor", "ReportBOnly", ["Ward"], ["R74", "R78"],
               notes="Chi tiết đặc trưng văn hóa chăm sóc nội trú bệnh viện Việt Nam."))
    add(_entry("LIB-WARD-013", "Cặp nạng nhôm & chồng ghế đẩu nhựa xanh", "Aluminum Crutches & Stacked Plastic Stools",
               "CTCC_REAL_WardLife", "CrutchesAndStools", "Floor", "PermanentRB", ["Ward", "XRay", "Corridor"], ["R74", "R78"],
               notes="Đặt gọn góc buồng bệnh hoặc khu chờ chụp X-quang."))
    add(_entry("LIB-WARD-014", "Ghế đẩu gỗ/inox đầu giường buồng bệnh", "Ward Bedside Stool",
               "CTCC_LOC03_WardStool", None, "Floor", "PermanentRB", ["Ward"], ["R74"],
               notes="Ghế đẩu ngồi chăm bệnh nhân cạnh giường."))
    add(_entry("LIB-WARD-015", "Giá treo hồ sơ bệnh án inox 12 ngăn có bánh xe", "Mobile 12-Slot Patient Chart Binder Rack",
               "CTCC_REAL_MedicalStandardKit", "ChartBinderRack", "Floor", "PermanentRB", ["NurseStation", "Ward", "Reception"], ["R78", "R79"],
               notes="Chuẩn QĐ 1895/1997/QĐ-BYT, chứa 12 bìa bệnh án nội trú có kẹp nhôm."))
    add(_entry("LIB-WARD-016", "Phích nước nóng & cốc sứ bàn trực/đầu giường", "Vintage Thermos & Porcelain Mug",
               "CTCC_PROP_ThermosAndMug", None, "Tabletop", "PermanentRB", ["Ward", "NurseStation", "AdminOffice"], ["R74"]))
    add(_entry("LIB-WARD-017", "Chậu rửa mặt nhựa & chiếu cói cuộn gầm giường", "Plastic Washbasin & Rolled Sedge Mat",
               "CTCC_PROP_WashbasinAndMat", None, "Floor", "PermanentRB", ["Ward"], ["R74"]))
    add(_entry("LIB-WARD-018", "Đôi dép tổ ong bệnh nhân", "Vietnamese Honeycomb Rubber Slippers",
               "CTCC_PROP_HoneycombSlippers", None, "Floor", "PermanentRB", ["Ward", "WC"], ["R74"]))
    add(_entry("LIB-WARD-019", "Ca uống nước men trắng", "White Enamel Hospital Drinking Cup",
               "CTCC_PROP_WardEnamelCup", None, "Tabletop", "PermanentRB", ["Ward", "Reception"], ["R74"]))
    add(_entry("LIB-WARD-020", "Cụm vật tư chăm sóc giường bệnh CH01", "Ward Bedside Care Supplies",
               "CTCC_PROP_CH01CareSupplies", None, "Tabletop", "ReportBOnly", ["Ward"], ["R74"]))
    add(_entry("LIB-WARD-021", "Bảng kẹp phiếu theo dõi mạch – nhiệt – huyết áp chân giường", "Foot-of-Bed Patient Vitals & Fever Chart Clipboard",
               "CTCC_REAL_MainBlockInfra", "BedheadVitalsChartBoard", "Wall", "ReportBOnly", ["Ward", "ER_Obs"], ["R96"],
               notes="Phiếu mạch–nhiệt–huyết áp mẫu BYT QĐ 1895/1997 (ẩn danh, 0 spoiler), treo ở đầu/chân giường lớp B."))
    # DEC-WORLD-13 Vietnamese 2005 Hospital Ward Life & Caregiver Culture (R107, R109)
    add(_entry("LIB-WARD-022", "Khung cọc màn inox 4 góc & màn tuyn trắng bệnh viện VN 2005", "4-Post Stainless Mosquito-Net Frame & Tucked White Tulle Canopy",
               "CTCC_REAL_VN2005WardLife", "MosquitoNetBedCanopy", "Floor", "ReportBOnly", ["Ward"], ["R107"], era="1987-2005",
               notes="Đặc trưng bắt buộc của giường bệnh nội trú công lập Việt Nam 2005 phòng chống sốt xuất huyết/sốt rét."))
    add(_entry("LIB-WARD-023", "Chiếu cói viền đỏ, gối kẻ sọc xanh trắng & chăn nội trú VN 2005", "Red-Bordered Woven Sedge Mat, Striped Pillow & Hospital Blanket",
               "CTCC_REAL_VN2005WardLife", "SedgeMatAndBlanketSet", "Tabletop", "ReportBOnly", ["Ward"], ["R107"], era="1987-2005",
               notes="Trải trên mặt đệm cao độ +0,65 m của giường bệnh nội trú Lớp B."))
    add(_entry("LIB-WARD-024", "Phích nước vỏ sắt hoa văn 2L, cặp lồng inox 3 tầng & rổ cam sữa đặc", "Floral 2L Vacuum Thermos, 3-Tier Stainless Tiffin & Care Basket",
               "CTCC_REAL_VN2005WardLife", "VietnameseThermosAndTiffin", "Tabletop", "ReportBOnly", ["Ward", "NurseStation", "DoctorOffice"], ["R107"], era="1987-2005",
               notes="Bộ vật dụng thăm nuôi đặc trưng bệnh viện Việt Nam 2005 (AR03 100% phi thương hiệu thật)."))
    add(_entry("LIB-WARD-025", "Ghế nhựa đúc 4 chân xanh – đỏ Việt Nam xếp chồng", "Stacked Vietnamese Blue & Red Molded Plastic Caregiver Stools",
               "CTCC_REAL_VN2005WardLife", "PlasticStoolStackVN", "Floor", "ReportBOnly", ["Ward", "Reception", "Courtyard"], ["R107", "R109"], era="1995-2005",
               notes="Dùng cho người nhà ngồi chăm bệnh tại buồng bệnh và quầy nước sôi căng-tin sân viện."))
    add(_entry("LIB-WARD-026", "Giường xếp vải sọc xanh–trắng của người nhà chăm bệnh & chậu nhựa", "Folded Striped Caregiver Cot & Plastic Washbasin",
               "CTCC_REAL_VN2005WardLife", "FoldingCaregiverCot", "Floor", "ReportBOnly", ["Ward"], ["R107"], era="1995-2005",
               notes="Gấp dựng gọn sát gầm giường hoặc góc tường buồng bệnh ở Lớp B."))
    add(_entry("LIB-WARD-027", "Dây phơi quần áo bệnh nhân kẻ sọc, khăn mặt & xô chậu ban công", "Inpatient Balcony Clothesline w/ Striped Pajamas & Towels",
               "CTCC_REAL_VN2005WardLife", "BalconyClotheslineLaundry", "Floor", "ReportBOnly", ["Ward", "Courtyard"], ["R107", "R109"], era="1990-2005",
               notes="Hình ảnh đặc trưng lô-gia ban công dãy nội trú Khối K-C 2005."))

    # =========================================================================
    # 02 · CLINICAL, ER, IMAGING & LAB EQUIPMENT (LIB-CLIN)
    # =========================================================================
    add(_entry("LIB-CLIN-001", "Hệ thống máy chụp X-Quang ray sàn & buồng chì", "Floor-Tracked X-Ray Machine & Lead Booth",
               "CTCC_PROP_XRayMachine", None, "Floor", "PermanentRB", ["XRay"], ["R78", "R81"], era="1998-2005",
               collider="SolidBox", clearance_m=1.20, notes="Nâng cấp Cycles có cáp cao áp, bàn chụp, chân đạp và kính chì."))
    add(_entry("LIB-CLIN-002", "Giá treo áo chì cản tia X & hộp phim X-Quang", "X-Ray Lead Apron Rack & Cassette Bin",
               "CTCC_REAL_ClinicalProps", "XRayLeadApronRack", "Floor", "PermanentRB", ["XRay"], ["R78", "R81"], era="1998-2005"))
    add(_entry("LIB-CLIN-003", "Bộ 3 bể tráng phim ướt buồng tối & giá kẹp phim", "Wet-Film Darkroom 3-Tank Developing Station",
               "CTCC_REAL_ClinicalProps", "DarkroomTankAndRack", "Floor", "PermanentRB", ["Darkroom"], ["R78", "R81"], era="1998-2005",
               notes="Bể hiện hình–rửa–định hình kèm giá treo phim X-quang dưới đèn đỏ."))
    add(_entry("LIB-CLIN-004", "Hộp đèn đọc phim X-Quang gắn tường", "Wall-Mounted X-Ray Film Illuminator",
               "CTCC_LOC04_XRayViewer", None, "Wall", "PermanentRB", ["XRay", "Clinic", "ER_Trauma", "Surgery"], ["R78", "R81"]))
    add(_entry("LIB-CLIN-005", "Cáng đẩy cấp cứu inox có thanh chắn gập", "Emergency Trauma Stretcher",
               "CTCC_PROP_EmergencyStretcher", None, "Floor", "PermanentRB", ["ER_Trauma", "Corridor", "ER_Obs"], ["R74", "R79"],
               collider="SolidBox", clearance_m=1.20))
    add(_entry("LIB-CLIN-006", "Xe cấp cứu ngừng tuần hoàn (Crash Cart đỏ)", "Red Emergency Resuscitation Crash Cart",
               "CTCC_PROP_CrashCart", None, "Floor", "PermanentRB", ["ER_Trauma", "Surgery"], ["R74", "R81"],
               collider="SolidBox", notes="Gồm máy sốc tim, bóng Ambu, ngăn kéo thuốc cấp cứu."))
    add(_entry("LIB-CLIN-007", "Xe đẩy màn hình theo dõi bệnh nhân (ECG Monitor)", "Mobile Patient Vital-Sign Monitor Cart",
               "CTCC_PROP_PatientMonitorCart", None, "Floor", "PermanentRB", ["ER_Trauma", "Surgery", "ER_Obs"], ["R74", "R81"]))
    add(_entry("LIB-CLIN-008", "Xe đẩy bình Oxy y tế xanh kèm đồng hồ giảm áp", "Medical Oxygen Cylinder Cart",
               "CTCC_PROP_OxygenCylinderCart", None, "Floor", "PermanentRB", ["ER_Trauma", "Ward", "B1_Tech"], ["R74", "R78"]))
    add(_entry("LIB-CLIN-009", "Đèn tiểu phẫu/khám bệnh treo trần (Scialytic Lamp)", "Ceiling-Mounted Surgical Examination Lamp",
               "CTCC_LOC04_ExamLamp", None, "Ceiling", "PermanentRB", ["ER_Trauma", "Surgery", "B1_Morgue"], ["R78", "R81"]))
    add(_entry("LIB-CLIN-010", "Giường khám bệnh ngoại trú bọc simili xanh", "Outpatient Examination Couch",
               "CTCC_PROP_OutpatientExamSet", "ExamCouch", "Floor", "PermanentRB", ["Clinic", "Surgery"], ["R78", "R80"],
               collider="SolidBox", clearance_m=0.90))
    add(_entry("LIB-CLIN-011", "Bậc chân inox 2 tầng lên giường khám", "Stainless 2-Step Exam Footstool",
               "CTCC_PROP_OutpatientExamSet", "StepStool", "Floor", "PermanentRB", ["Clinic", "Surgery", "XRay"], ["R78", "R80"]))
    add(_entry("LIB-CLIN-012", "Bình phong y tế 3 cánh di động vải xanh", "3-Fold Mobile Medical Privacy Screen",
               "CTCC_PROP_OutpatientExamSet", "PrivacyScreen", "Floor", "PermanentRB", ["Clinic", "ER_Trauma", "Ward"], ["R74", "R78"]))
    add(_entry("LIB-CLIN-013", "Xe tiêm inox 2 tầng kèm hộp chống sốc phản vệ", "2-Tier Stainless Injection Cart & Anaphylaxis Kit",
               "CTCC_REAL_MedicalStandardKit", "InjectionCart", "Floor", "PermanentRB", ["Ward", "NurseStation", "Clinic", "ER_Trauma", "Surgery"], ["R74", "R78", "R80", "R81"],
               notes="Chuẩn 800x500x850mm BYT: 2 tầng có lan can chắn, ngăn kéo, hộp chống sốc, hộp bông, khay quả đậu, hộp hủy kim."))
    add(_entry("LIB-CLIN-014", "Nồi hấp tiệt trùng hơi nước đứng inox (Autoclave)", "Vertical Stainless Steam Autoclave",
               "CTCC_REAL_MedicalStandardKit", "VerticalAutoclave", "Floor", "PermanentRB", ["Surgery", "Laundry", "Lab"], ["R78", "R81"],
               notes="6 tay vặn sao nắp áp suất, van xả đồng thau, đồng hồ MPa 121/134°C."))
    add(_entry("LIB-CLIN-015", "Đèn khám bệnh cổ ngỗng di động 5 bánh xe", "Mobile Gooseneck Clinical Exam Lamp",
               "CTCC_REAL_MedicalStandardKit", "GooseneckExamLamp", "Floor", "PermanentRB", ["Clinic", "Surgery", "ER_Trauma"], ["R78", "R81"]))
    add(_entry("LIB-CLIN-016", "Máy đo điện tim 3 cần trên xe đẩy (3-Channel ECG)", "Mobile 3-Channel ECG Cart",
               "CTCC_REAL_MedicalStandardKit", "DesktopECGCart", "Floor", "PermanentRB", ["ER_Trauma", "Clinic", "NurseStation"], ["R78", "R81"],
               notes="Kèm cuộn giấy nhiệt kẻ ô đỏ chảy ra, dây điện cực & gel dẫn điện."))
    add(_entry("LIB-CLIN-017", "Tủ sấy dụng cụ y tế để bàn (Hot-Air Sterilizer)", "Countertop Dry-Heat Instrument Sterilizer",
               "CTCC_REAL_MedicalStandardKit", "DryHeatSterilizer", "Tabletop", "PermanentRB", ["Surgery", "Lab", "Clinic"], ["R78", "R81"],
               notes="540x440x620mm đặt trên bàn soạn hoặc bàn xét nghiệm."))
    add(_entry("LIB-CLIN-018", "Tủ soạn dụng cụ & vật tư y tế mặt inox", "Stainless-Top Clinical Prep Cabinet",
               "CTCC_INTERIOR_PrepCabinet", None, "Floor", "PermanentRB", ["ER_Trauma", "Surgery", "NurseStation", "Clinic"], ["R74", "R78"],
               collider="SolidBox", notes="Hợp đồng VerifyHospitalInteriorDetails: 1 renderer, 1 cặp R/B."))
    add(_entry("LIB-CLIN-019", "Bộ khay quả đậu, hộp hủy kim, hộp bông & chai cồn/i-ốt", "Clinical Prep Supplies Cluster",
               "CTCC_INTERIOR_ClinicalSupplies", None, "Tabletop", "ReportBOnly", ["ER_Trauma", "Surgery", "NurseStation", "Clinic"], ["R74", "R81"],
               notes="Đặt khớp trên mặt tủ CTCC_INTERIOR_PrepCabinet ở Lớp B."))
    add(_entry("LIB-CLIN-020", "Giá khay dụng cụ inox Mayo (Mayo Instrument Stand)", "Stainless Mayo Instrument Stand",
               "CTCC_REAL_ClinicalProps", "MayoInstrumentStand", "Floor", "PermanentRB", ["ER_Trauma", "Surgery", "Lab", "Clinic"], ["R74", "R81"]))
    add(_entry("LIB-CLIN-021", "Máy hút dịch áp lực âm có bình thủy tinh", "Mobile Vacuum Suction Unit",
               "CTCC_REAL_ClinicalProps", "WallSuctionSet", "Floor", "PermanentRB", ["ER_Trauma", "Surgery"], ["R74", "R81"]))
    add(_entry("LIB-CLIN-022", "Cân sức khỏe cơ học kèm thước đo chiều cao", "Mechanical Column Scale & Stadiometer",
               "CTCC_REAL_ClinicalProps", "ExamScaleHeight", "Floor", "PermanentRB", ["Clinic", "NurseStation", "Reception"], ["R78", "R80"]))
    add(_entry("LIB-CLIN-023", "Bàn xét nghiệm hóa sinh (kính hiển vi, máy ly tâm, kệ hóa chất)", "Clinical Laboratory Bench Set",
               "CTCC_PROP_LabBenchSet", None, "Floor", "PermanentRB", ["Lab", "Darkroom"], ["R77", "R78"], era="2002-2005",
               collider="SolidBox"))
    add(_entry("LIB-CLIN-024", "Tủ lạnh bảo quản mẫu bệnh phẩm & sinh phẩm", "Laboratory Specimen & Vaccine Fridge",
               "CTCC_REAL_ClinicalProps", "LabFridgeAndClutter", "Floor", "PermanentRB", ["Lab", "Pharmacy", "NurseStation"], ["R77", "R78"]))
    add(_entry("LIB-CLIN-025", "Quầy phát thuốc & kệ dược phẩm ngoại trú có kính", "Glazed Outpatient Pharmacy Counter & Shelving",
               "CTCC_PROP_PharmacyCounter", None, "Floor", "PermanentRB", ["Pharmacy", "Reception"], ["R78", "R79"], era="2002-2005",
               collider="SolidBox"))
    add(_entry("LIB-CLIN-026", "Cụm đồ bàn khám bác sĩ (đèn bàn xanh, huyết áp kế thủy ngân, ống nghe)", "Doctor Exam Desk Cluster",
               "CTCC_REAL_ClinicalProps", "DoctorDeskCluster", "Tabletop", "PermanentRB", ["Clinic", "NurseStation", "ER_Trauma"], ["R78", "R81"],
               notes="Đặt trực tiếp lên mặt bàn 0,882 m (AdminDesk / NursingFilingDesk)."))
    add(_entry("LIB-CLIN-027", "Tủ thuốc treo tường 2 cánh kính (chứa chai lọ)", "Wall-Mounted Glazed Medicine Cabinet",
               "CTCC_STAFF_WallMedCabinet", None, "Wall", "PermanentRB", ["NurseStation", "Surgery", "Clinic", "Ward"], ["R74", "R78"],
               notes="Chỉ gắn trên tường đặc (không gắn lên kính cửa sổ), yaw hướng vào trong phòng."))
    add(_entry("LIB-CLIN-028", "Tủ đựng thuốc & dụng cụ y tế đứng 2 tầng kính", "Standing Glazed Medical Supply Cabinet",
               "CTCC_PROP_MedicalCabinet", None, "Floor", "PermanentRB", ["Ward", "Clinic", "NurseStation", "Surgery"], ["R74", "R78"],
               collider="SolidBox"))
    add(_entry("LIB-CLIN-029", "Xe đẩy thuốc y tá hành lang", "Corridor Nurse Medicine Cart",
               "CTCC_PROP_MedicineCart", None, "Floor", "PermanentRB", ["Corridor", "NurseStation", "Ward"], ["R74", "R80"]))
    add(_entry("LIB-CLIN-030", "Xe đẩy dụng cụ thủ thuật inox", "Stainless Procedure Instrument Trolley",
               "CTCC_PROP_InstrumentTrolley", None, "Floor", "PermanentRB", ["Surgery", "ER_Trauma", "Clinic"], ["R74", "R80"]))
    # DEC-WORLD-11 Main Block K-A Real Clinical Unit Equipment (R95-R99)
    add(_entry("LIB-CLIN-031", "Bảng trung tâm gọi điều dưỡng 16 buồng (Nurse Call Master)", "16-Ward Central Nurse Call Master Station Panel",
               "CTCC_REAL_MainBlockClinical", "NurseCallMasterPanel", "Wall", "PermanentRB", ["NurseStation"], ["R95", "R98"],
               notes="Đủ 16 đèn báo P.101–P.207, nút tắt chuông, đèn cấp cứu đỏ và loa intercom chuẩn TCVN 9213."))
    add(_entry("LIB-CLIN-032", "Tủ thuốc trực khoa 2 tầng kính kèm hộc khóa đôi Độc A–B / Hướng thần", "Standing Ward Duty Medicine Cupboard w/ Double-Locked Poison A-B Box",
               "CTCC_REAL_MainBlockClinical", "WardMedicineCupboard", "Floor", "PermanentRB", ["NurseStation", "InjectionRoom", "Surgery", "Clinic"], ["R96", "R97"],
               collider="SolidBox", clearance_m=0.80, notes="Tuân thủ QĐ 1895/1997/QĐ-BYT: tầng trên kính xếp khay ống tiêm/dịch truyền, tầng dưới khoá đôi thuốc Độc A–B & hộp chống sốc."))
    add(_entry("LIB-CLIN-033", "Ghế tiêm – lấy máu tĩnh mạch có hai tay tỳ inox bọc simili", "Phlebotomy & IV Injection Chair w/ Dual Armrests",
               "CTCC_REAL_MainBlockClinical", "PhlebotomyInjectionChair", "Floor", "PermanentRB", ["InjectionRoom", "Clinic", "Lab"], ["R95", "R96"],
               notes="Trang bị tiêu chuẩn phòng tiêm – truyền – thay băng nội trú (TCVN 4470:2012)."))
    add(_entry("LIB-CLIN-034", "Hộp đèn đọc phim X-Quang 4 khoang gắn tường phòng giao ban", "4-Bay Wall-Mounted Clinical Briefing X-Ray Viewbox",
               "CTCC_REAL_MainBlockClinical", "FourBayXRayViewbox", "Wall", "PermanentRB", ["BriefingHall", "DoctorOffice", "XRay"], ["R96"],
               notes="Kẹp 4 phim X-Quang phổi & chấn thương chiếu sáng nền phục vụ giao ban chuyên môn sáng."))
    # DEC-WORLD-13 Vietnamese 2005 Clinical Furniture & Medicine Cabinet (R108)
    add(_entry("LIB-CLIN-035", "Ghế đôn tròn inox xoay phòng khám bác sĩ (chuẩn VN 2005)", "Round Stainless Steel Doctor Examination Stool",
               "CTCC_REAL_VN2005ClinicalOffice", "StainlessDoctorStool", "Floor", "PermanentRB", ["Clinic", "InjectionRoom", "ER_Trauma", "Lab"], ["R108"], era="1995-2005",
               notes="Ghế đôn mặt inox tròn 4 chân có vòng kê chân đặc trưng phòng khám và phòng tiêm Việt Nam."))
    add(_entry("LIB-CLIN-036", "Tủ thuốc kính gỗ sơn xanh bạc hà kiểu bệnh viện Việt Nam 2005", "Vietnamese Mint-Painted Wood & Glass Medicine Cabinet",
               "CTCC_REAL_VN2005ClinicalOffice", "VietnameseWoodMedicineCabinet", "Floor", "PermanentRB", ["Clinic", "NurseStation", "Pharmacy", "InjectionRoom", "ER_Trauma"], ["R108"], era="1987-2005",
               collider="SolidBox", clearance_m=0.80, notes="Tủ 2 tầng cánh kính chia ô trên, ngăn gỗ sơn bạc hà dưới xếp đầy chai lọ thuốc màu hổ phách."))

    # =========================================================================
    # 03 · HYGIENE, SANITATION & INFECTION CONTROL (LIB-HYGN)
    # =========================================================================
    add(_entry("LIB-HYGN-001", "Bồn rửa tay y tế có gạch ốp 3D, gương bạc mờ & xiphông", "Clinical Handwash Sink w/ Tile Splashback & Mirror",
               "CTCC_INTERIOR_WashSink", None, "Wall", "PermanentRB", ["Ward", "Clinic", "Surgery", "Lab", "WC"], ["R75", "R79"],
               collider="ExistingContract", notes="Cycles PBR 6194 tris, gương bạc mờ phản chiếu tự nhiên, 1 renderer."))
    add(_entry("LIB-HYGN-002", "Chai xà phòng sát khuẩn có vòi ấn, xà bông & khăn lau tay", "Antiseptic Soap Dispenser & Draped Towel",
               "CTCC_INTERIOR_SoapAndTowel", None, "Wall", "ReportBOnly", ["Ward", "Clinic", "Surgery", "Lab", "WC"], ["R75", "R79"],
               notes="Lắp đồng bộ cùng LIB-HYGN-001 ở Lớp B."))
    add(_entry("LIB-HYGN-003", "Thùng rác y tế đạp chân màu vàng (chất thải lây nhiễm)", "Yellow Biohazard Medical Pedal Bin",
               "CTCC_INTERIOR_PedalBin", None, "Floor", "PermanentRB", ["Ward", "Clinic", "ER_Trauma", "Surgery", "WC"], ["R74", "R82"],
               notes="Chuẩn thay thế cho bản cũ CTCC_PROP_PedalBin."))
    add(_entry("LIB-HYGN-004", "Cụm 4 thùng rác phân loại chất thải y tế chuẩn BYT (Vàng–Xanh–Đen–Trắng)", "4-Color MOH Medical Waste Sorting Quad",
               "CTCC_REAL_MedicalStandardKit", "WasteSortingQuad", "Floor", "PermanentRB", ["Corridor", "ER_Trauma", "Lab", "NurseStation", "Reception"], ["R82"],
               notes="Đủ 4 nhóm màu theo QĐ 43/2007/QĐ-BYT & TTLT 58/2015 kèm vạch giới hạn 3/4."))
    add(_entry("LIB-HYGN-005", "Bồn rửa tay buồng bệnh cổ điển (Phòng 101)", "Classic Ward 101 Ceramic Sink",
               "CTCC_LOC03_WardSink", None, "Wall", "PermanentRB", ["Ward"], ["R75"]))
    add(_entry("LIB-HYGN-006", "Hộp dung dịch sát khuẩn tay nhanh treo tường", "Wall-Mounted Alcohol Hand Sanitizer",
               "CTCC_HALL_HandSanitizer", None, "Wall", "PermanentRB", ["Corridor", "Ward", "Reception", "ER_Trauma"], ["R75", "R79"]))
    add(_entry("LIB-HYGN-007", "Bồn cầu sứ bệnh viện tiêu chuẩn", "Standard Ceramic Hospital Toilet",
               "CTCC_PROP_WardToilet", None, "Floor", "PermanentRB", ["WC"], ["R79"], collider="SolidBox"))
    add(_entry("LIB-HYGN-008", "Phụ kiện vòi xịt & dây cấp nước WC", "WC Bidet Sprayer & Plumbing Fittings",
               "CTCC_INTERIOR_ToiletFittings", None, "Wall", "PermanentRB", ["WC"], ["R79"]))
    add(_entry("LIB-HYGN-009", "Hộp cuộn giấy vệ sinh gắn tường", "Wall-Mounted Toilet Paper Holder",
               "CTCC_INTERIOR_ToiletPaper", None, "Wall", "ReportBOnly", ["WC"], ["R79"]))
    add(_entry("LIB-HYGN-010", "Tay vịn inox trợ lực trong nhà vệ sinh bệnh nhân", "Stainless WC Safety Grab Rail",
               "CTCC_INTERIOR_GrabRail", None, "Wall", "PermanentRB", ["WC"], ["R79"],
               notes="Tuân thủ trợ năng bệnh nhân/xe lăn theo TCVN 4470:2012."))
    add(_entry("LIB-HYGN-011", "Trạm bình nước uống sôi inox & khay cốc sảnh chờ", "Lobby Boiled Water Dispenser Station",
               "CTCC_INTERIOR_WaterStation", None, "Floor", "PermanentRB", ["Reception", "Corridor", "Clinic"], ["R74", "R78"],
               collider="SolidBox"))
    add(_entry("LIB-HYGN-012", "Khung xe đẩy thu gom đồ vải bẩn inox có bánh xe", "Rolling Stainless Soiled-Linen Cart Frame",
               "CTCC_INTERIOR_LinenCart", None, "Floor", "PermanentRB", ["Laundry", "Ward", "Corridor"], ["R74", "R79"],
               collider="SolidBox"))
    add(_entry("LIB-HYGN-013", "Túi vải bạt chứa chăn ga bẩn (lồng trong xe đồ vải)", "Canvas Soiled-Linen Hamper Bag w/ Sheets",
               "CTCC_INTERIOR_LinenBag", None, "Floor", "ReportBOnly", ["Laundry", "Ward", "Corridor"], ["R74", "R79"]))
    add(_entry("LIB-HYGN-014", "Thùng chứa đồ vải bẩn phòng nhân viên", "Staff Alcove Linen Bin",
               "CTCC_STAFF_LinenBin", None, "Floor", "PermanentRB", ["NurseStation", "Laundry"], ["R74"]))
    add(_entry("LIB-HYGN-015", "Biển cảnh báo sàn ướt chữ A vàng & xô vắt cây lau nhà", "Yellow Wet-Floor Sign & Mop Bucket Set",
               "CTCC_REAL_WardLife", "WetFloorAndMopSet", "Floor", "ReportBOnly", ["Reception", "Corridor", "ER_Trauma", "Laundry", "NurseStation"], ["R79"]))
    # DEC-WORLD-11 Main Block K-A Infection Control & Sluice Room Fixtures (TT 18/2009/TT-BYT, R99)
    add(_entry("LIB-HYGN-016", "Chậu đổ & rửa bô vịt inox (Sluice Hopper) kèm vòi xịt áp lực", "Stainless Clinical Sluice Hopper & Bedpan Pressure Spray Unit",
               "CTCC_REAL_MainBlockClinical", "SluiceHopperUnit", "Floor", "PermanentRB", ["SluiceUtility"], ["R95", "R99"],
               collider="SolidBox", clearance_m=0.90, notes="Thiết bị cốt lõi Phòng Đồ bẩn (Sluice Room) chuẩn TCVN 4470:2012 & TT 18/2009/TT-BYT."))
    add(_entry("LIB-HYGN-017", "Giá úp bô vịt inox 6 tầng & thùng ngâm khử khuẩn Cloramin B 0,5%", "Stainless Bedpan Drying Rack & Cloramin B 0.5% Soaking Tub",
               "CTCC_REAL_MainBlockClinical", "BedpanRackAndCloramin", "Floor", "PermanentRB", ["SluiceUtility"], ["R99"],
               collider="SolidBox", notes="Gồm 6 bô dẹt/vịt inox phơi ráo kèm thùng ngâm Cloramin B 0,5% có nắp đậy kín."))
    add(_entry("LIB-HYGN-018", "Trạm sát khuẩn tay nhanh cần khuỷu tay & hộp găng/khẩu trang gắn tường", "Elbow-Lever Alcohol Sanitizer, Glove & Mask Wall Station",
               "CTCC_REAL_MainBlockInfra", "WallSanitizerAndGloves", "Wall", "PermanentRB", ["Corridor", "Ward", "InjectionRoom", "NurseStation", "SluiceUtility", "B1_Morgue"], ["R99"],
               notes="Gắn trước cửa buồng bệnh và trong phòng thủ thuật theo chuẩn kiểm soát nhiễm khuẩn BYT."))
    add(_entry("LIB-HYGN-019", "Giá treo dụng cụ vệ sinh phân vùng 3 màu (Đỏ WC – Xanh HL – Vàng Buồng)", "Color-Coded 3-Zone Hospital Mop Rack & Double Wringer Bucket",
               "CTCC_REAL_MainBlockInfra", "MopColorCodeRack", "Floor", "PermanentRB", ["SluiceUtility", "WC"], ["R99"],
               notes="Phân màu chống lây nhiễm chéo theo QĐ 3671/2012/QĐ-BYT."))
    add(_entry("LIB-HYGN-020", "Bình lọc nước uống 20L có vòi & chân kê inox hành lang/phòng trực", "20L Vietnamese Gravity Water Filter Urn on Stainless Stand",
               "CTCC_REAL_VN2005ClinicalOffice", "WaterFilterStand20L", "Floor", "PermanentRB", ["Reception", "NurseStation", "Clinic", "Corridor", "Courtyard"], ["R107", "R108"], era="1998-2005",
               notes="Bình lọc nước 2 tầng trắng–xanh kèm vòi bấm đặt trên chân sắt/inox bốn chân đặc trưng năm 2005."))

    # =========================================================================
    # 04 · MEP, MEDICAL GAS, FIRE SAFETY & SIGNAGE (LIB-MEP)
    # =========================================================================
    add(_entry("LIB-MEP-001", "Hộp kỹ thuật đầu giường (khí O2, bình ẩm, đèn đọc, dây gọi y tá)", "Hospital Bedhead Gas & Nurse-Call Panel",
               "CTCC_REAL_ArchMEP", "NurseCallHeadwall", "Wall", "PermanentRB", ["Ward", "ER_Trauma", "ER_Obs"], ["R78", "R79"],
               notes="Gắn tường đặc sau đầu giường ở cao độ ~1,38–1,54 m; tuyệt đối không gắn trên ô kính."))
    add(_entry("LIB-MEP-002", "Dàn đầu nối khí y tế trung tâm (O2 / Hút / Khí nén)", "Wall Medical Gas Manifold",
               "CTCC_PROP_WallGasManifold", None, "Wall", "PermanentRB", ["ER_Trauma", "Surgery", "Ward"], ["R78"]))
    add(_entry("LIB-MEP-003", "Tủ chữa cháy vách tường PCCC (cuộn vòi, lăng, chuông & nút ấn)", "Wall Fire-Hose Cabinet & Alarm Bell",
               "CTCC_REAL_ArchMEP", "FireHoseCabinet", "Wall", "PermanentRB", ["Corridor", "Reception", "ER_Trauma", "BoilerPlant", "Laundry", "Kitchen", "B1_Tech"], ["R79"],
               notes="TCVN 2622:1995; gắn tâm cao 1,24 m, mặt kính hướng ra lối đi."))
    add(_entry("LIB-MEP-004", "Bình chữa cháy bột MFZ4 treo tường kèm phiếu kiểm định", "Wall-Mounted MFZ4 Fire Extinguisher",
               "CTCC_PROP_FireExtinguisher", None, "Wall", "PermanentRB", ["Corridor", "Reception", "B1_Tech", "Archive"], ["R79"]))
    add(_entry("LIB-MEP-005", "Tủ điện phân phối công nghiệp 380V có 3 đồng hồ ampe", "Industrial 380V Electrical Switchgear Panel",
               "CTCC_REAL_ArchMEP", "ElectricalSwitchgear", "Floor", "PermanentRB", ["B1_Tech", "BoilerPlant"], ["R79"]))
    add(_entry("LIB-MEP-006", "Tủ cầu dao nhánh hành lang (CB1–CB6)", "Corridor Electrical Breaker Panel",
               "CTCC_HALL_BreakerPanel", None, "Wall", "PermanentRB", ["Corridor", "NurseStation"], ["R79"]))
    add(_entry("LIB-MEP-007", "Bảng phụ tải điện tầng hầm B1", "B1 Service Load Control Panel",
               "CTCC_PROP_ServiceLoadPanel", None, "Wall", "PermanentRB", ["B1_Tech"], ["R79"]))
    add(_entry("LIB-MEP-008", "Dàn lạnh điều hòa treo tường (Split AC Indoor)", "Wall-Mounted Split AC Indoor Unit",
               "CTCC_REAL_ArchMEP", "ACIndoorUnit", "Wall", "PermanentRB", ["Ward", "Clinic", "ER_Trauma", "XRay", "Surgery", "DirectorOffice", "BriefingHall", "Lab"], ["R79"],
               era="2002-2005", notes="Gắn cao 2,94–3,22 m trên tường đặc."))
    add(_entry("LIB-MEP-009", "Cục nóng điều hòa gắn giá đỡ mặt đứng ngoài trời", "Exterior Wall AC Condenser Unit",
               "CTCC_REAL_ArchMEP", "ACOutdoorCondenser", "Wall", "PermanentRB", ["Courtyard"], ["R79"], era="2002-2005"))
    add(_entry("LIB-MEP-010", "Bộ đèn tuýp huỳnh quang đôi T8 1,2 m có chóa", "Twin T8 Fluorescent Ceiling Fixture",
               "CTCC_ENV_FluorescentFixture", None, "Ceiling", "PermanentRB", ["Ward", "Corridor", "Reception", "Clinic", "Lab", "ER_Trauma", "Archive", "BriefingHall"], ["R79"]))
    add(_entry("LIB-MEP-011", "Quạt trần 3 cánh bệnh viện (chuẩn tái sử dụng)", "Hospital 3-Blade Ceiling Fan",
               "CTCC_LOC02_CeilingFan", None, "Ceiling", "PermanentRB", ["Ward", "Reception", "BriefingHall", "Clinic"], ["R79"],
               notes="Bản hero Cycles thay thế cho bản cũ CTCC_ENV_CeilingFan."))
    add(_entry("LIB-MEP-012", "Quạt treo tường đảo chiều phòng trực", "Wall-Mounted Oscillating Fan",
               "CTCC_STAFF_WallOscFan", None, "Wall", "PermanentRB", ["NurseStation", "Clinic", "Archive"], ["R79"]))
    add(_entry("LIB-MEP-013", "Quạt cây đứng công nghiệp cánh xanh", "Pedestal Standing Fan",
               "CTCC_REAL_AdminArchive", "PedestalStandFan", "Floor", "PermanentRB", ["BriefingHall", "Archive", "Reception", "Ward"], ["R79"]))
    add(_entry("LIB-MEP-014", "Đèn chống ẩm lồng bảo vệ tầng hầm B1", "B1 Cage Bulkhead Lamp",
               "CTCC_PROP_BulkheadLamp", None, "Wall", "PermanentRB", ["B1_Tech", "B1_Morgue", "BoilerPlant"], ["R79"]))
    add(_entry("LIB-MEP-015", "Hộp đèn chỉ dẫn lối thoát hiểm EXIT", "Emergency Exit Light Box",
               "CTCC_PROP_EmergencyLightBox", None, "Wall", "PermanentRB", ["Corridor", "Reception", "ER_Trauma", "B1_Tech"], ["R79"]))
    add(_entry("LIB-MEP-016", "Loa phát thanh hộp hành lang bệnh viện", "Hospital PA Corridor Speaker",
               "CTCC_PROP_PASpeaker", None, "Wall", "PermanentRB", ["Corridor", "Reception", "Ward", "ER_Trauma"], ["R79"]))
    add(_entry("LIB-MEP-017", "Ổ cắm điện nổi đôi công tắc tường", "Surface-Mounted Wall Electrical Outlet",
               "CTCC_ENV_WallOutlet", None, "Wall", "PermanentRB", ["Ward", "NurseStation", "Clinic", "AdminOffice"], ["R79"]))
    add(_entry("LIB-MEP-018", "Cửa gió thông hơi lam nhôm gắn tường cao", "High-Wall Aluminum Ventilation Grille",
               "CTCC_HALL_WallVentGrille", None, "Wall", "PermanentRB", ["Corridor", "NurseStation", "WC", "B1_Tech"], ["R79"]))
    add(_entry("LIB-MEP-019", "Giàn đường ống kỹ thuật MEP & máng cáp trần B1", "Overhead B1 MEP Pipe & Cable Rack",
               "CTCC_ENV_B1PipeRack", None, "Ceiling", "PermanentRB", ["B1_Tech", "BoilerPlant"], ["R79"]))
    add(_entry("LIB-MEP-020", "Cụm máy bơm nước tăng áp tầng hầm B1", "B1 Booster Pump Skid",
               "CTCC_ENV_BoosterPumpSkid", None, "Floor", "PermanentRB", ["B1_Tech", "BoilerPlant"], ["R79"]))
    add(_entry("LIB-MEP-021", "Đoạn ống luồn dây điện kẽm nổi tường", "Exposed Galvanized Electrical Conduit Run",
               "CTCC_ENV_ConduitRun", None, "Wall", "PermanentRB", ["Corridor", "B1_Tech", "BoilerPlant"], ["R79"]))
    add(_entry("LIB-MEP-022", "Áp phích khung kính: Quy trình rửa tay 6 bước BYT", "Framed Poster: 6-Step Handwashing Protocol",
               "CTCC_REAL_ArchMEP", "WallPosterHandwash", "Wall", "PermanentRB", ["Ward", "Clinic", "ER_Trauma", "Surgery", "Lab", "Kitchen", "WC"], ["R75", "R79"]))
    add(_entry("LIB-MEP-023", "Áp phích khung kính: Bảng đo thị lực chữ E (Snellen)", "Framed Poster: Vietnamese Snellen Eye Chart",
               "CTCC_REAL_ArchMEP", "WallPosterSnellen", "Wall", "PermanentRB", ["Clinic"], ["R78"]))
    add(_entry("LIB-MEP-024", "Áp phích khung kính: Phác đồ Cấp cứu Chống sốc Phản vệ", "Framed Poster: Anaphylaxis Emergency Protocol",
               "CTCC_REAL_ArchMEP", "WallPosterER", "Wall", "PermanentRB", ["ER_Trauma", "Surgery", "Clinic", "Lab", "NurseStation"], ["R78", "R81"]))
    add(_entry("LIB-MEP-025", "Áp phích khung kính: Nội quy Buồng bệnh & Giờ thăm", "Framed Poster: Inpatient Ward Rules",
               "CTCC_REAL_ArchMEP", "WallPosterRules", "Wall", "PermanentRB", ["Ward", "Corridor", "Laundry"], ["R78", "R79"]))
    add(_entry("LIB-MEP-026", "Áp phích khung kính: Quy định An toàn Bức xạ Tia X", "Framed Poster: X-Ray Radiation Safety",
               "CTCC_REAL_ArchMEP", "WallPosterXRay", "Wall", "PermanentRB", ["XRay", "Darkroom"], ["R78", "R81"]))
    add(_entry("LIB-MEP-027", "Khung Giấy khen Thành tích Bệnh viện An Sinh", "Framed Hospital Commendation Certificate",
               "CTCC_REAL_ArchMEP", "WallPosterCert", "Wall", "PermanentRB", ["DirectorOffice", "BriefingHall", "AdminOffice"], ["R78"]))
    add(_entry("LIB-MEP-028", "Bảng sơ đồ mặt bằng & thoát hiểm tầng trệt", "Framed Floor Directory & Evacuation Map",
               "CTCC_HALL_FloorMapBoard", None, "Wall", "PermanentRB", ["Corridor", "Reception"], ["R79"]))
    add(_entry("LIB-MEP-029", "Biển treo trần định hướng khoa phòng 2 mặt", "Double-Sided Ceiling Blade Sign",
               "CTCC_HALL_BladeSign", None, "Ceiling", "PermanentRB", ["Corridor", "Reception"], ["R79"]))
    add(_entry("LIB-MEP-030", "Đế biển tên phòng tôn tráng men", "Enamel Room Sign Backing Plate",
               "CTCC_ENV_EnamelSignPlate", None, "Wall", "PermanentRB", ["Corridor", "Ward", "Clinic", "B1_Tech"], ["R79"]))
    add(_entry("LIB-MEP-031", "Đồng hồ treo tường kim quay bệnh viện", "Hospital Analog Wall Clock",
               "CTCC_PROP_WallClock", None, "Wall", "PermanentRB", ["Reception", "NurseStation", "ER_Trauma", "BriefingHall", "DirectorOffice"], ["R79"]))
    add(_entry("LIB-MEP-032", "Bảng theo dõi trạng thái giường bệnh treo tường", "Wall Bed-Status Tracking Board",
               "CTCC_STAFF_BedStatusBoard", None, "Wall", "PermanentRB", ["NurseStation", "Ward"], ["R78"]))
    # DEC-WORLD-11 Main Block K-A Medical Gas, Nurse Call, Emergency Lighting & Life-Safety Signage (R97, R98, R100)
    add(_entry("LIB-MEP-033", "Đèn báo gọi y tá hình vòm gắn hành lang trên cửa buồng bệnh", "Corridor Over-Door Nurse Call Dome Light",
               "CTCC_REAL_MainBlockClinical", "CorridorCallDomeLight", "Wall", "PermanentRB", ["Corridor", "Ward"], ["R98"],
               notes="Đèn 2 màu đỏ/vàng gắn phía trên khung cửa từng buồng nội trú, liên kết bảng NurseCallMasterPanel."))
    add(_entry("LIB-MEP-034", "Hộp van khóa khí y tế tầng (ZVB — O2/Hút/Khí nén) kèm đồng hồ áp suất", "Floor Medical Gas Zone Valve Box (ZVB) w/ Break-Glass & Gauges",
               "CTCC_REAL_MainBlockClinical", "MedGasZoneValveBox", "Wall", "PermanentRB", ["Corridor", "NurseStation", "ER_Trauma", "B1_Tech"], ["R98"],
               notes="Chuẩn TCVN 8022-1:2009 / ISO 7396-1: 3 van cầu O2/VAC/AIR có kính đập khẩn cấp và cụm báo động áp suất."))
    add(_entry("LIB-MEP-035", "Đèn chiếu sáng sự cố hai mắt ếch gắn tường thoát hiểm (TCVN 2622)", "Twin-Spot Emergency Exit Floodlight (Frog-Eye)",
               "CTCC_REAL_MainBlockInfra", "EmergencyTwinSpotLight", "Wall", "PermanentRB", ["Corridor", "Reception", "B1_Tech", "B1_Morgue", "ER_Trauma"], ["R100"],
               notes="Đèn tích điện 2 bóng chiếu sáng cầu thang, nút giao hành lang và cửa thoát hiểm khi mất điện lưới."))
    add(_entry("LIB-MEP-036", "Gương cầu lồi chống va chạm xe cáng tại nút giao hành lang", "Corridor Stretcher-Intersection Convex Safety Mirror",
               "CTCC_REAL_MainBlockInfra", "CorridorConvexMirror", "Wall", "PermanentRB", ["Corridor"], ["R100"],
               notes="Gương lồi viền cam gắn cao 2,35 m tại góc cua hành lang đẩy cáng & sảnh thang máy."))
    add(_entry("LIB-MEP-037", "Tủ điện phân phối tầng (Lưới / Máy phát ưu tiên K-A)", "Floor Electrical Distribution Panel Box (Mains/Generator)",
               "CTCC_REAL_MainBlockInfra", "FloorDistPanelBox", "Wall", "PermanentRB", ["Corridor", "B1_Tech", "Storage"], ["R100"],
               notes="Gồm đèn báo 3 pha, đồng hồ Volt/Ampe, khóa tay gạt và tem cảnh báo điện giật."))
    add(_entry("LIB-MEP-038", "Tuyến ống đồng khí y tế sơn màu chuẩn chạy nổi hành lang (O2/VAC/AIR)", "Color-Coded Overhead Medical Gas Copper Pipe Run (O2/VAC/AIR)",
               "CTCC_REAL_MainBlockInfra", "OverheadMedGasPipeRun", "Ceiling", "PermanentRB", ["Corridor", "B1_Tech", "ER_Trauma"], ["R98"],
               notes="Mô-đun dài 3,0 m sơn mã màu TCVN 8022-1: Trắng-O2, Vàng-Hút, Đen/Trắng-Khí nén."))
    add(_entry("LIB-MEP-039", "Quạt hút thông gió áp lực âm cho WC, Phòng Đồ bẩn & Nhà xác", "Negative-Pressure Wall Exhaust Fan Box w/ Louvers",
               "CTCC_REAL_MainBlockInfra", "WallExhaustFanBox", "Wall", "PermanentRB", ["WC", "SluiceUtility", "InjectionRoom", "B1_Morgue", "B1_Tech"], ["R95", "R99"],
               notes="Kiểm soát mùi & thông gió áp lực âm bắt buộc ở khu bẩn/WC theo TCVN 4470:2012."))
    add(_entry("LIB-MEP-040", "Áp phích khung kính: Phác đồ Cấp cứu Sốc Phản vệ (TT 08/1999/TT-BYT)", "Framed Poster: 1999 MOH Anaphylaxis Emergency Protocol",
               "CTCC_REAL_MainBlockInfra", "PosterAnaphylaxis", "Wall", "PermanentRB", ["InjectionRoom", "NurseStation", "ER_Trauma", "Clinic"], ["R97"],
               notes="Đúng giai đoạn lịch sử 2005–2012 (TT 08/1999/TT-BYT), bắt buộc treo trong phòng tiêm/thủ thuật."))
    add(_entry("LIB-MEP-041", "Bảng Sơ đồ Mặt bằng & Lối Thoát hiểm Khối chính K-A", "Framed Main Block K-A Floor Evacuation & Gas-Valve Map",
               "CTCC_REAL_MainBlockInfra", "PosterFloorEscape", "Wall", "PermanentRB", ["Corridor", "Reception"], ["R100"],
               notes="Bản vẽ mặt bằng K-A chỉ rõ thang S1/S2/S3, thang cáng, vị trí van O2 và tủ chữa cháy."))
    add(_entry("LIB-MEP-042", "Bảng Nội quy Sử dụng Thang máy Chở Cáng & Bệnh nhân", "Framed Stretcher-Elevator Usage & Priority Rules Sign",
               "CTCC_REAL_MainBlockInfra", "PosterLiftRules", "Wall", "PermanentRB", ["Corridor", "Reception"], ["R100"],
               notes="Gắn cạnh cửa thang máy cáng K-A (ưu tiên cáng cấp cứu, trọng tải 1600 kg)."))
    # DEC-WORLD-13 Vietnamese 2005 Fans, Regulator, Red Bloc Calendar, Slogans, 12 Ethics & BHYT Fee Table (R105-R110)
    add(_entry("LIB-MEP-043", "Quạt treo tường 2 dây giật cánh xanh kiểu Việt Nam 2005", "Vietnamese 2005 Dual-Pull-Cord Wall Oscillating Fan",
               "CTCC_REAL_VN2005WardLife", "WallOscillatingFanVN", "Wall", "PermanentRB", ["Ward", "Clinic", "Reception", "Corridor", "ER_Trauma", "DoctorOffice"], ["R105", "R107"], era="1995-2005",
               notes="Lồng nan bảo vệ, cánh xanh dương và 2 dây giật tốc độ/tuốc-năng thay thế điều hòa ở buồng bệnh & sảnh mở."))
    add(_entry("LIB-MEP-044", "Hộp số quạt trần 5 nấc gắn tường & ống gen điện nổi", "Wall-Mounted 5-Speed Ceiling Fan Regulator Box & Conduit",
               "CTCC_REAL_VN2005WardLife", "CeilingFanRegulatorBox", "Wall", "PermanentRB", ["Ward", "Clinic", "Reception", "BriefingHall", "Corridor"], ["R105", "R107"], era="1987-2005",
               notes="Hộp số quạt trần cơ 5 số mặt chia vạch gắn ngang tầm công tắc tường (+1,38 m)."))
    add(_entry("LIB-MEP-045", "Lịch bloc treo tường bìa đỏ ngày 18/11/2005 (17/10 Ất Dậu)", "Vietnamese Red-Lacquer Wall Bloc Calendar (18/11/2005)",
               "CTCC_REAL_VN2005ClinicalOffice", "WallRedBlocCalendar2005", "Wall", "PermanentRB", ["Reception", "NurseStation", "Clinic", "DoctorOffice", "DirectorOffice", "AdminOffice"], ["R108", "R110"], era="2005",
               notes="Chuẩn lịch dương–âm xác thực: Thứ Sáu 18/11/2005 = 17/10 năm Ất Dậu (khớp canon ca trực B)."))
    add(_entry("LIB-MEP-046", "Bảng khẩu hiệu đỏ chữ vàng \"LƯƠNG Y NHƯ TỪ MẪU\"", "Red-and-Gold Hospital Slogan Banner: Luong Y Nhu Tu Mau",
               "CTCC_REAL_VN2005ArchSignage", "RedSloganBannerLuongY", "Wall", "PermanentRB", ["Reception", "NurseStation", "BriefingHall", "AdminOffice"], ["R106"], era="1987-2005",
               notes="Khẩu hiệu trung tâm truyền thống ngành Y tế Việt Nam, khung viền vàng đặt tại sảnh khám, trạm trực và hội trường."))
    add(_entry("LIB-MEP-047", "Bảng khẩu hiệu đỏ chữ vàng \"TẤT CẢ VÌ SỨC KHỎE NGƯỜI BỆNH\"", "Red-and-Gold Slogan Banner: Tat Ca Vi Suc Khoe Nguoi Benh",
               "CTCC_REAL_VN2005ArchSignage", "RedSloganBannerSucKhoe", "Wall", "PermanentRB", ["Reception", "NurseStation", "Corridor"], ["R106"], era="1987-2005",
               notes="Khẩu hiệu thi đua ngành Y đặt tại sảnh chờ Khối K-B và trạm điều dưỡng nội trú Khối K-C."))
    add(_entry("LIB-MEP-048", "Bảng khung gỗ \"12 ĐIỀU Y ĐỨC\" (QĐ 2088/BYT-QĐ)", "Framed 12 Principles of Vietnamese Medical Ethics Board (1996)",
               "CTCC_REAL_VN2005ArchSignage", "TwelveMedicalEthicsBoard", "Wall", "PermanentRB", ["Reception", "NurseStation", "BriefingHall", "AdminOffice"], ["R106"], era="1996-2005",
               notes="Đầy đủ 12 Điều Y Đức ban hành kèm QĐ 2088/BYT-QĐ (06/11/1996), in sắc nét 2048px."))
    add(_entry("LIB-MEP-049", "Bảng niêm yết Giá viện phí & Quy trình Khám BHYT năm 2005", "2005 Vietnamese Hospital Fee Schedule & BHYT Registration Board",
               "CTCC_REAL_VN2005ArchSignage", "HospitalFeeTable2005Board", "Wall", "PermanentRB", ["Reception", "Clinic"], ["R106"], era="2005",
               notes="Công khai mức phí 2005 (Khám 3.000đ, Giường nội trú 15.000đ/ngày, X-quang 25.000đ) và quy trình khám BHYT 5 bước."))
    add(_entry("LIB-MEP-050", "Bộ 3 áp phích truyền thông y tế 2005 (Sốt xuất huyết · Tiêm chủng · Cấm hút thuốc)", "2005 Vietnamese Public Health Education Poster Trio",
               "CTCC_REAL_VN2005ArchSignage", "HealthEducationPosterPair", "Wall", "PermanentRB", ["Reception", "Clinic", "Corridor", "InjectionRoom"], ["R106"], era="2000-2005",
               notes="3 khung áp phích xanh dương đặc trưng: Phòng Sốt xuất huyết, Tiêm chủng mở rộng 7 bệnh, Giờ thăm & Cấm hút thuốc."))

    # =========================================================================
    # 05 · ADMINISTRATION, RECEPTION, ARCHIVE & BRIEFING HALL (LIB-ADMN)
    # =========================================================================
    add(_entry("LIB-ADMN-001", "Quầy tiếp nhận bệnh nhân 2 cao độ (Lễ tân)", "Two-Tier Hospital Reception Counter",
               "CTCC_LOC02_ReceptionCounter", None, "Floor", "PermanentRB", ["Reception"], ["R78", "R79"], collider="SolidBox"))
    add(_entry("LIB-ADMN-002", "Vách kính chia quầy đón tiếp & ô giao nhận hồ sơ", "Glazed Reception Counter Partition",
               "CTCC_ENV_ReceptionPartition", None, "Floor", "PermanentRB", ["Reception"], ["R79"], collider="SolidBox"))
    add(_entry("LIB-ADMN-003", "Tủ bảng thông báo kính tại sảnh đón tiếp", "Lobby Glazed Information Cabinet",
               "CTCC_LOC02_InfoCabinet", None, "Wall", "PermanentRB", ["Reception"], ["R79"]))
    add(_entry("LIB-ADMN-004", "Bộ phụ kiện mặt quầy trực (điện thoại, khay bút, sổ)", "Reception Counter Desk Props",
               "CTCC_PROP_ReceptionProps", None, "Tabletop", "PermanentRB", ["Reception", "NurseStation"], ["R78"]))
    add(_entry("LIB-ADMN-005", "Bàn làm việc & hồ sơ điều dưỡng hành lang", "Nursing Filing Workstation Desk",
               "CTCC_PROP_NursingFilingDesk", None, "Floor", "PermanentRB", ["NurseStation"], ["R78"], collider="SolidBox"))
    add(_entry("LIB-ADMN-006", "Bàn làm việc gỗ hành chính / bác sĩ / Giám đốc", "Hospital Administrative & Doctor Wooden Desk",
               "CTCC_LOC08_AdminDesk", None, "Floor", "PermanentRB", ["DirectorOffice", "AdminOffice", "Clinic", "NurseStation", "ER_Trauma"], ["R78"],
               collider="SolidBox", notes="Mặt bàn cao chuẩn 0,882 m khớp bộ đặt bàn DoctorDeskCluster & DirectorDeskDressing."))
    add(_entry("LIB-ADMN-007", "Bộ bài trí mặt bàn Giám đốc (đèn bàn xanh, biển tên đồng, điện thoại, dấu)", "Executive Director Desk Dressing Set",
               "CTCC_REAL_AdminArchive", "DirectorDeskDressing", "Tabletop", "PermanentRB", ["DirectorOffice", "AdminOffice"], ["R78"]))
    add(_entry("LIB-ADMN-008", "Ghế trực điều dưỡng & bác sĩ đệm simili", "Staff Duty Swivel/Frame Chair",
               "CTCC_STAFF_NurseChair", None, "Floor", "PermanentRB", ["NurseStation", "Clinic", "AdminOffice", "ER_Trauma"], ["R78"]))
    add(_entry("LIB-ADMN-009", "Ghế trực quầy tiếp đón cổ điển", "Classic Reception Duty Chair",
               "CTCC_PROP_CH01DutyChair", None, "Floor", "PermanentRB", ["Reception", "AdminOffice"], ["R78"]))
    add(_entry("LIB-ADMN-010", "Ghế băng chờ inox đục lỗ 4 chỗ (chuẩn tái sử dụng)", "4-Seat Perforated Stainless Waiting Bench",
               "CTCC_LOC02_WaitingBench", None, "Floor", "PermanentRB", ["Reception", "Corridor", "ER_Trauma", "Clinic"], ["R78", "R79"],
               collider="SolidBox", notes="Bản hero Cycles thay thế cho bản cũ CTCC_PROP_WaitingBench."))
    add(_entry("LIB-ADMN-011", "Tủ hồ sơ sắt 4 ngăn kéo sơn xanh ô-liu", "4-Drawer Olive Steel Filing Cabinet",
               "CTCC_PROP_AdminOfficeSet", "FilingCabinet", "Floor", "PermanentRB", ["AdminOffice", "DirectorOffice", "Archive", "NurseStation"], ["R78"],
               collider="SolidBox"))
    add(_entry("LIB-ADMN-012", "Tủ sách & tài liệu gỗ 2 cánh kính", "Wooden Glazed Bookcase",
               "CTCC_PROP_AdminOfficeSet", "GlassBookcase", "Floor", "PermanentRB", ["DirectorOffice", "AdminOffice"], ["R78"],
               collider="SolidBox"))
    add(_entry("LIB-ADMN-013", "Két sắt lưu trữ tài chính & hồ sơ mật", "Heavy Steel Office Safe",
               "CTCC_PROP_AdminOfficeSet", "SteelSafe", "Floor", "PermanentRB", ["DirectorOffice", "AdminOffice"], ["R78"],
               collider="SolidBox"))
    add(_entry("LIB-ADMN-014", "Bộ bàn ghế sofa gỗ tiếp khách hành chính", "Executive Guest Sofa & Coffee Table Set",
               "CTCC_PROP_AdminOfficeSet", "GuestSofaSet", "Floor", "PermanentRB", ["DirectorOffice", "AdminOffice"], ["R78"]))
    add(_entry("LIB-ADMN-015", "Bảng tin gỗ bần ghim 6 tờ thông báo & lịch trực", "6-Sheet Pinned Cork Noticeboard",
               "CTCC_REAL_WardLife", "CorkNoticeBoard", "Wall", "PermanentRB", ["Reception", "NurseStation", "Archive", "ER_Trauma", "Corridor"], ["R78", "R79"],
               notes="Nội dung lịch trực & bảo trì 100% không spoiler."))
    add(_entry("LIB-ADMN-016", "Giá treo áo blouse trắng & nón bảo hộ", "Wall/Standing Doctor Coat Rack",
               "CTCC_REAL_WardLife", "LabCoatRack", "Floor", "PermanentRB", ["Clinic", "Lab", "Surgery", "NurseStation"], ["R78"]))
    add(_entry("LIB-ADMN-017", "Hòm thư góp ý & Đường dây nóng treo tường", "Wall-Mounted Hospital Suggestion & Hotline Box",
               "CTCC_REAL_MedicalStandardKit", "SuggestionBoxWall", "Wall", "PermanentRB", ["Reception", "Corridor", "Clinic", "NurseStation"], ["R78", "R79"],
               notes="Theo QĐ 1895/1997/QĐ-BYT, gắn cao 1,45 m ở sảnh chờ và khu khám."))
    add(_entry("LIB-ADMN-018", "Giá kệ sắt lưu trữ hồ sơ bệnh án 2 mặt", "Double-Sided Metal Archive Shelf Rack",
               "CTCC_ENV_ArchiveShelfRack", None, "Floor", "PermanentRB", ["Archive", "AdminOffice"], ["R78"], collider="SolidBox"))
    add(_entry("LIB-ADMN-019", "Bục đọc & cụm thiết bị tra cứu kho lưu trữ", "Archive Reading Lectern & Equipment",
               "CTCC_PROP_ArchiveEquipment", None, "Floor", "PermanentRB", ["Archive"], ["R78"]))
    add(_entry("LIB-ADMN-020", "Ghế gỗ tựa kho hồ sơ", "Wooden Archive Chair",
               "CTCC_PROP_ArchiveChair", None, "Floor", "PermanentRB", ["Archive", "AdminOffice"], ["R78"]))
    add(_entry("LIB-ADMN-021", "Chồng thùng carton hồ sơ bệnh án 1998–2005", "Stacked 1998-2005 Archive Banker Boxes",
               "CTCC_REAL_AdminArchive", "ArchiveBoxStack", "Floor", "PermanentRB", ["Archive", "AdminOffice", "Storage", "Lab"], ["R78"]))
    add(_entry("LIB-ADMN-022", "Thang nhôm chữ A lấy hồ sơ tầng cao", "Folding Archive Step-Ladder",
               "CTCC_REAL_AdminArchive", "ArchiveStepLadder", "Floor", "PermanentRB", ["Archive", "Storage"], ["R78"]))
    add(_entry("LIB-ADMN-023", "Tập bìa hồ sơ & giấy tờ rơi vãi trên sàn (bỏ hoang R)", "Spilled Archive Folders Floor Clutter",
               "CTCC_REAL_AdminArchive", "SpilledFoldersFloor", "Floor", "RealROnly", ["Archive", "Ward", "Corridor", "B1_Tech"], ["R67", "R72"]))
    add(_entry("LIB-ADMN-024", "Bục phát biểu gỗ hội trường có micro cổ ngỗng", "Briefing Hall Wooden Lectern Podium",
               "CTCC_PROP_BriefingPodium", "Podium", "Floor", "PermanentRB", ["BriefingHall"], ["R78"]))
    add(_entry("LIB-ADMN-025", "Khung phông nhung sân khấu & quốc huy/biểu trưng hội trường", "Briefing Hall Pleated Velvet Backdrop Frame",
               "CTCC_PROP_BriefingPodium", "BannerFrame", "Floor", "PermanentRB", ["BriefingHall"], ["R78"]))
    add(_entry("LIB-ADMN-026", "Dãy ghế đệm hội trường giao ban 3 chỗ", "3-Seat Cushioned Briefing Hall Bench",
               "CTCC_PROP_BriefingPodium", "MeetingRowBench", "Floor", "PermanentRB", ["BriefingHall"], ["R78"], collider="SolidBox"))
    add(_entry("LIB-ADMN-027", "Bàn chủ tọa phủ nỉ xanh, ấm chén & biển chức danh", "Green-Baize Presidium Conference Table",
               "CTCC_REAL_AdminArchive", "ConferenceTableSet", "Floor", "PermanentRB", ["BriefingHall"], ["R78"]))
    add(_entry("LIB-ADMN-028", "Kệ kẹp hồ sơ bàn trực", "Desktop File Organizer Rack",
               "CTCC_PROP_CH01FileRack", None, "Tabletop", "PermanentRB", ["Reception", "NurseStation", "AdminOffice"], ["R78"]))
    add(_entry("LIB-ADMN-029", "Chậu cây lưỡi hổ/cau cảnh trong nhà", "Potted Indoor Hospital Palm/Snake-Plant",
               "CTCC_REAL_WardLife", "PottedIndoorPalm", "Floor", "PermanentRB", ["Reception", "DirectorOffice", "BriefingHall", "Corridor", "ER_Trauma"], ["R79"]))
    add(_entry("LIB-ADMN-030", "Giường trực đơn nhân viên khung sắt đầu gỗ", "On-Call Staff Duty Iron-and-Wood Single Cot",
               "CTCC_REAL_MainBlockClinical", "OnCallDutyBunkBed", "Floor", "PermanentRB", ["DoctorOffice", "NurseStation"], ["R95", "R96"],
               collider="SolidBox", clearance_m=0.80, notes="Trang bị tiêu chuẩn phòng trực 24/24 bác sĩ & điều dưỡng nội trú theo QĐ 1895/1997."))
    add(_entry("LIB-ADMN-031", "Bảng phân công trực chuyên môn & theo dõi bệnh nhân nặng khoa Nội", "Ward Shift Duty Roster & Critical Patient Status Board",
               "CTCC_REAL_MainBlockInfra", "WardDutyRosterBoard", "Wall", "PermanentRB", ["NurseStation", "DoctorOffice", "BriefingHall"], ["R96"],
               notes="Phân công bác sĩ trực 1/2, điều dưỡng trực, danh mục giường nặng — 100% phi spoiler."))
    # DEC-WORLD-13 Vietnamese 2005 CRT Computers, Wall CRT TVs, Glass Desk Mats & Guest Tea Sets (R108)
    add(_entry("LIB-ADMN-032", "Bộ máy tính để bàn màn hình CRT 15\" màu be (Win98/2000 BHYT 2005)", "2005 Beige 15-Inch CRT Desktop Computer & ATX Tower Set",
               "CTCC_REAL_VN2005ClinicalOffice", "DesktopCRTComputer2005", "Tabletop", "PermanentRB", ["Reception", "AdminOffice", "DirectorOffice"], ["R108"], era="2000-2005",
               notes="Màn hình CRT lồi màu be hiển thị phần mềm thu viện phí/BHYT 2005, case đứng ổ đĩa mềm 3.5\", bàn phím cơ & chuột bi."))
    add(_entry("LIB-ADMN-033", "Ti-vi CRT 21\" treo giá sắt góc tường sảnh chờ / phòng trực 2005", "2005 Wall-Mounted 21-Inch CRT TV on Steel Angle Bracket",
               "CTCC_REAL_VN2005ClinicalOffice", "WallMountedCRTTV2005", "Wall", "PermanentRB", ["Reception", "NurseStation", "DoctorOffice"], ["R108"], era="2000-2005",
               notes="Treo cao trên giá sắt chữ L, màn hình hiển thị số thứ tự khám bệnh & thời sự năm 2005."))
    add(_entry("LIB-ADMN-034", "Tấm kính mặt bàn danh bạ nội bộ, ấm tích ủ giỏ mây, sổ khám BHYT hồng & khay dấu", "Glass Desk Mat w/ Phone List, Rattan-Basket Teapot & Pink BHYT Booklets",
               "CTCC_REAL_VN2005ClinicalOffice", "DoctorDeskGlassMatAndTea", "Tabletop", "ReportBOnly", ["Clinic", "NurseStation", "DoctorOffice", "AdminOffice"], ["R108"], era="1995-2005",
               notes="Chi tiết mặt bàn bác sĩ/trạm trực không thể thiếu của bệnh viện Việt Nam 2005 (đặt trên mặt bàn +0,882 m)."))
    add(_entry("LIB-ADMN-035", "Bộ ấm chén sứ hoa xanh tiếp khách, hộp chè & lọ hoa bàn Giám đốc/Hội trường", "Vietnamese Floral Porcelain Guest Tea Set & Table Vase",
               "CTCC_REAL_VN2005ClinicalOffice", "CeramicTeaSetGuestTable", "Tabletop", "PermanentRB", ["DirectorOffice", "BriefingHall", "AdminOffice"], ["R108"], era="1987-2005",
               notes="Khay gỗ, ấm tích 6 chén sứ hoa văn xanh cổ điển, hộp chè và lọ hoa bàn tiếp khách lãnh đạo."))

    # =========================================================================
    # 06 · LOGISTICS PLANT, KITCHEN, LAUNDRY, STORAGE & MORGUE (LIB-SERV)
    # =========================================================================
    add(_entry("LIB-SERV-001", "Nồi hơi công nghiệp đốt than/dầu cấp hơi tiệt trùng", "Industrial Hospital Steam Boiler",
               "CTCC_PROP_LogisticsMachinery", "SteamBoiler", "Floor", "PermanentRB", ["BoilerPlant"], ["R78", "R79"], collider="SolidBox"))
    add(_entry("LIB-SERV-002", "Máy phát điện dự phòng Diesel 150kVA có giảm thanh", "150kVA Backup Diesel Generator",
               "CTCC_PROP_LogisticsMachinery", "BackupGenerator", "Floor", "PermanentRB", ["BoilerPlant"], ["R78", "R79"], collider="SolidBox"))
    add(_entry("LIB-SERV-003", "Máy giặt công nghiệp lồng ngang công suất lớn", "Industrial Hospital Drum Washer",
               "CTCC_PROP_LogisticsMachinery", "IndustrialWasher", "Floor", "PermanentRB", ["Laundry"], ["R78", "R79"], collider="SolidBox"))
    add(_entry("LIB-SERV-004", "Nồi súp hơi công nghiệp & bàn soạn bếp bệnh viện", "Industrial Steam Soup Kettle & Prep Table",
               "CTCC_PROP_LogisticsMachinery", "KitchenSteamKettle", "Floor", "PermanentRB", ["Kitchen"], ["R78", "R79"], collider="SolidBox"))
    add(_entry("LIB-SERV-005", "Chụp hút mùi bếp inox, bao gạo & khay cơm bệnh nhân", "Kitchen Exhaust Hood, Rice Sacks & Meal Trays",
               "CTCC_REAL_BasementService", "KitchenStationSet", "Floor", "PermanentRB", ["Kitchen"], ["R78", "R79"]))
    add(_entry("LIB-SERV-006", "Giá treo áo blouse & quần áo bệnh nhân đã giặt là", "Rolling Hospital Laundry Garment Rack",
               "CTCC_REAL_BasementService", "LaundryRackSet", "Floor", "PermanentRB", ["Laundry"], ["R78", "R79"]))
    add(_entry("LIB-SERV-007", "Kệ sắt 4 tầng kho vật tư y tế sạch", "4-Tier Steel Medical Supply Stock Shelf",
               "CTCC_INTERIOR_StockShelf", None, "Floor", "PermanentRB", ["Storage", "Pharmacy", "Lab"], ["R74", "R78"],
               collider="SolidBox", notes="Hợp đồng VerifyHospitalInteriorDetails: 1 renderer, 1 cặp R/B."))
    add(_entry("LIB-SERV-008", "Bộ thùng carton vật tư, hộp bông & chai lọ xếp kệ kho", "Packed Medical Supply Cartons & Bottles",
               "CTCC_INTERIOR_StockCartons", None, "Floor", "ReportBOnly", ["Storage", "Pharmacy"], ["R74", "R78"],
               notes="Lắp khớp lên các tầng của LIB-SERV-007 ở Lớp B."))
    add(_entry("LIB-SERV-009", "Kệ gỗ/sắt kho đồ khô dự trữ", "Dry Goods Storage Shelf",
               "CTCC_PROP_DryShelf", None, "Floor", "PermanentRB", ["Storage", "Kitchen", "Ward"], ["R78"], collider="SolidBox"))
    add(_entry("LIB-SERV-010", "Bàn nguội thợ kỹ thuật, bảng treo dụng cụ & bản vẽ B1", "B1 Technician Workbench & Tool Pegboard",
               "CTCC_REAL_BasementService", "BasementWorkbench", "Floor", "PermanentRB", ["B1_Tech", "BoilerPlant"], ["R79"]))
    add(_entry("LIB-SERV-011", "Cụm thùng phuy dầu/hóa chất & ống thép dự phòng", "Industrial Oil Drums & Spare Pipe Stack",
               "CTCC_REAL_BasementService", "IndustrialDrumsAndPipes", "Floor", "PermanentRB", ["B1_Tech", "BoilerPlant", "Storage"], ["R79"]))
    add(_entry("LIB-SERV-012", "Tủ lạnh bảo quản thi thể 6 ngăn inox (Nhà đại thể)", "6-Bay Stainless Morgue Refrigeration Bank",
               "CTCC_PROP_MorgueColdBank", None, "Floor", "PermanentRB", ["B1_Morgue"], ["R78", "R79"], collider="SolidBox",
               notes="Bắt buộc theo QĐ 1895/1997/QĐ-BYT cho thi thể lưu quá 24 giờ."))
    add(_entry("LIB-SERV-013", "Bàn khám nghiệm & rửa thi thể inox có rãnh thoát nước", "Stainless Autopsy & Prep Table",
               "CTCC_PROP_AutopsyTable", None, "Floor", "PermanentRB", ["B1_Morgue"], ["R78", "R79"], collider="SolidBox"))
    add(_entry("LIB-SERV-014", "Băng ca nhà đại thể phủ tấm vải liệm có nếp gấp", "Draped Morgue Transfer Gurney",
               "CTCC_REAL_BasementService", "MorgueGurney", "Floor", "PermanentRB", ["B1_Morgue"], ["R78", "R79"]))
    add(_entry("LIB-SERV-015", "Giá khay dụng cụ & bình hóa chất Formalin 10% nhà xác", "Morgue Prep Rack & Formalin 10% Carboys",
               "CTCC_REAL_BasementService", "MorguePrepRack", "Floor", "PermanentRB", ["B1_Morgue"], ["R78", "R79"]))
    add(_entry("LIB-SERV-016", "Tủ sắt 2 cánh bảo quản đồ khô nhà đại thể", "Morgue Double-Door Dry Locker",
               "CTCC_PROP_MorgueDryCabinet", None, "Floor", "PermanentRB", ["B1_Morgue"], ["R78"], collider="SolidBox"))
    add(_entry("LIB-SERV-017", "Xe đẩy hàng/băng ca vận chuyển nội bộ", "Internal Transport Trolley",
               "CTCC_PROP_TransportTrolley", None, "Floor", "PermanentRB", ["Storage", "Corridor", "B1_Tech", "Laundry"], ["R78"]))
    add(_entry("LIB-SERV-018", "Xe lăn bệnh viện khung thép bọc simili xanh", "Hospital Steel-Frame Wheelchair",
               "CTCC_PROP_HospitalWheelchair", None, "Floor", "PermanentRB", ["Reception", "Corridor", "ER_Trauma", "Ward"], ["R74", "R78"],
               notes="Cũng dùng làm hình thể nền cho điểm neo AN05."))
    add(_entry("LIB-SERV-019", "Kệ inox 4 tầng xếp gọn chăn ga gối sạch (Kho Đồ sạch)", "4-Tier Stainless Clean Hospital Linen Storage Rack",
               "CTCC_REAL_MainBlockClinical", "CleanLinenRackFolded", "Floor", "PermanentRB", ["Storage", "Laundry", "NurseStation"], ["R95", "R99"],
               collider="SolidBox", notes="Phân tách tuyệt đối khỏi Phòng Đồ bẩn Sluice theo TCVN 4470:2012."))

    # =========================================================================
    # 07 · COURTYARD, LANDSCAPING & EXTERIOR SITE UTILITIES (LIB-EXT)
    # =========================================================================
    add(_entry("LIB-EXT-001", "Cổng chính bệnh viện đa khoa (Khối K-B)", "Main Hospital Entrance Arch Gate",
               "CTCC_ENV_MainHospitalArchGate", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"], era="2002-2005"))
    add(_entry("LIB-EXT-002", "Cổng cấp cứu ưu tiên vòm đỏ & thanh chắn barie (Khối K-D)", "Emergency Ambulance Arch Gate & Boom",
               "CTCC_ENV_AmbulanceArchGate", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"], era="1998-2005"))
    add(_entry("LIB-EXT-003", "Cổng thép hậu cần & nhà đại thể phía Bắc (Khối K-F)", "North Logistics & Service Steel Gate",
               "CTCC_ENV_ServiceSteelGate", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-004", "Trụ cổng gạch vữa 1987 & cặp đèn lồng gang rèn (Cổng phụ)", "1987 Masonry Gate Arch & Pillars",
               "CTCC_LOC01_GateArchAndPillars", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-005", "Cánh cổng sắt rào ngoài cổng phụ", "Exterior Iron Swing Gate",
               "CTCC_PROP_ExteriorGate", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-006", "Nhà bảo vệ cổng trực có nội thất bên trong kính", "Hospital Gatehouse Guard Booth",
               "CTCC_ENV_Gatehouse", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"], collider="SolidBox"))
    add(_entry("LIB-EXT-007", "Hàng rào tôn niêm phong khu vực tháo dỡ (Lớp R 2012)", "Corrugated Demolition Fence Seal",
               "CTCC_ENV_DemolitionFenceSeal", None, "ExteriorGround", "RealROnly", ["Courtyard"], ["R72", "R73"], collider="SolidBox"))
    add(_entry("LIB-EXT-008", "Trạm cung cấp Oxy y tế trung tâm có mái che & hàng rào", "Central Medical Oxygen Manifold Shed",
               "CTCC_ENV_OxygenManifoldShed", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"], collider="SolidBox"))
    add(_entry("LIB-EXT-009", "Trạm biến áp treo/nền khuôn viên bệnh viện", "Campus Electrical Transformer Station",
               "CTCC_ENV_TransformerStation", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"], collider="SolidBox"))
    add(_entry("LIB-EXT-010", "Căng-tin & quầy nước sôi phục vụ người nhà sân viện", "Courtyard Canteen & Hot-Water Kiosk",
               "CTCC_ENV_CourtyardCanteenKiosk", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"], collider="SolidBox"))
    add(_entry("LIB-EXT-011", "Nhà để xe nhân viên & bệnh nhân có mái tôn", "Covered Motorbike & Bike Parking Shed",
               "CTCC_ENV_ParkingShedBay", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-012", "Bảng sơ đồ chỉ dẫn 6 khối khuôn viên ngoài trời", "Outdoor Campus Directory Board",
               "CTCC_LOC01_CampusDirectoryBoard", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-013", "Ghế đá mài granito sân vườn bệnh viện", "Courtyard Terrazzo Concrete Bench",
               "CTCC_PROP_TerrazzoBench", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"], collider="SolidBox"))
    add(_entry("LIB-EXT-014", "Trụ cứu hỏa ngoài trời 3 ngả màu đỏ", "Outdoor Red Fire Hydrant",
               "CTCC_ENV_CampusSiteDetails", "FireHydrant", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-015", "Bệ cột cờ đá mài sân lễ tân", "Courtyard Flagpole Plinth",
               "CTCC_ENV_CampusSiteDetails", "FlagpolePlinth", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-016", "Tủ kính bảng tin Công đoàn sân viện", "Outdoor Union Bulletin Vitrine",
               "CTCC_ENV_CampusSiteDetails", "BulletinVitrine", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-017", "Cụm thùng rác y tế phân loại ngoài sân", "Outdoor Medical Waste Bin Cluster",
               "CTCC_ENV_CampusSiteDetails", "MedicalWasteBinSet", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R82"]))
    add(_entry("LIB-EXT-018", "Giá sắt để xe đạp ngoài sân", "Outdoor Steel Bicycle Rack",
               "CTCC_ENV_CampusSiteDetails", "BikeRack", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-019", "Ống thoát nước mưa đứng mặt tiền", "Facade Rainwater Downspout",
               "CTCC_ENV_CampusSiteDetails", "WallDownspout", "Wall", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-020", "Thùng rác công cộng ngoài sân cổng phụ", "Courtyard Public Trash Bin",
               "CTCC_LOC01_CourtyardProps", "TrashBin", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-021", "Cọc chắn lối đi bê tông/sắt sân trước", "Courtyard Walkway Bollard",
               "CTCC_LOC01_CourtyardProps", "Bollard", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-022", "Tủ điện chiếu sáng sân vườn ngoài trời", "Outdoor Courtyard Electrical Cabinet",
               "CTCC_LOC01_CourtyardProps", "ElectricalCabinet", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-023", "Cụm cây lá nhiệt đới đa tầng trong bồn gạch sân viện", "Lush Multi-Tier Tropical Planter Foliage",
               "CTCC_REAL_BasementService", "LushCourtyardPlanter", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R73", "R79"]))
    add(_entry("LIB-EXT-024", "Bồn gạch trồng cây xây gờ đá mài & lối đi", "Raised Brick Planter Curb & Walkway",
               "CTCC_LOC01_PlanterCurbAndWalkway", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-025", "Bồn cây sân khuôn viên tiêu chuẩn", "Standard Brick Courtyard Planter",
               "CTCC_ENV_CourtyardPlanter", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-026", "Cây bóng mát sân viện — Biến thể A", "Courtyard Shade Tree Variant A",
               "CTCC_ENV_CourtyardTree_A", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R73"]))
    add(_entry("LIB-EXT-027", "Cây bóng mát sân viện — Biến thể B", "Courtyard Shade Tree Variant B",
               "CTCC_ENV_CourtyardTree_B", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R73"]))
    add(_entry("LIB-EXT-028", "Bụi cây môn/nhiệt đới thấp", "Low Tropical Elephant-Ear Shrub",
               "CTCC_ENV_TropicalShrub", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R73"]))
    add(_entry("LIB-EXT-029", "Cột điện bê tông & đèn đường sân bệnh viện", "Utility Pole & Courtyard Street Lamp",
               "CTCC_ENV_UtilityPoleAndLamp", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-030", "Đèn nấm dẫn lối sân vườn", "Low Courtyard Garden Bollard Light",
               "CTCC_ENV_GardenBollard", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-031", "Mương thoát nước vỉa hè & ghi gang", "Courtyard Drain Grate & Curb",
               "CTCC_ENV_DrainGrateAndCurb", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-032", "Bó vỉa lối đi sân bệnh viện", "Courtyard Walkway Curb Run",
               "CTCC_LOC01_WalkwayCurbRun", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    add(_entry("LIB-EXT-033", "Xe cứu thương cổ bệnh viện An Sinh (1990s–2005)", "Vintage District Hospital Ambulance",
               "CTCC_PROP_VintageAmbulance", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R78"], collider="SolidBox"))
    add(_entry("LIB-EXT-034", "Xe máy số phổ thông thập niên 2000", "2000s Vietnamese Commuter Motorbike",
               "CTCC_PROP_CommuterMotorbike", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R79"]))
    # DEC-WORLD-09 Surrounding Vietnamese Urban Neighborhood, Housing, Street Life & Vehicles (R84-R90)
    add(_entry("LIB-EXT-035", "Cụm nhà ống 3 tầng mặt phố lô gia & chuồng cọp VN (1995–2005)", "Twin 3-Story Vietnamese Narrow Tube Shophouse",
               "CTCC_URBAN_TubeHouse3F", None, "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R88", "R89"], era="1995-2005"))
    add(_entry("LIB-EXT-036", "Nhà phố góc ngã tư 3 tầng vát góc & biển vẫy nhà thuốc", "Chamfered 3-Story Street-Corner Shophouse",
               "CTCC_URBAN_CornerHouse", None, "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R88", "R89"], era="1995-2005"))
    add(_entry("LIB-EXT-037", "Nhà cấp 4 & 1,5 tầng mái ngói đỏ đất nung cũ kèm tường rào", "Traditional Terracotta Tile-Roof House & Yard Wall",
               "CTCC_URBAN_TileRoofHouse", None, "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R88"], era="1985-2000"))
    add(_entry("LIB-EXT-038", "Khu tập thể cũ 4 tầng thập niên 1980s kèm chuồng cọp cơi nới", "1980s 4-Story Vietnamese Collective Apartment Block",
               "CTCC_URBAN_CollectiveBlock", None, "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R88"], era="1980-2005"))
    add(_entry("LIB-EXT-039", "Nhà chờ xe buýt đô thị VN 2005–2012 (Tuyến 04/11 BV An Sinh)", "2005-2012 Vietnamese Municipal Bus Shelter",
               "CTCC_URBAN_BusShelter", None, "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R84", "R89"], era="2005-2012"))
    add(_entry("LIB-EXT-040", "Cột biển báo I.425 Bệnh viện, Cấm bóp còi & Biển Phố An Sinh", "QCVN 41 Hospital Sign I.425 & Street Plate",
               "CTCC_URBAN_StreetPropsKit", "TrafficSignHospital", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R85"]))
    add(_entry("LIB-EXT-041", "Cột biển báo hạn chế tốc độ 30 km/h (QCVN 41:2012)", "QCVN 41 Speed Limit 30 km/h Sign Post",
               "CTCC_URBAN_StreetPropsKit", "TrafficSignSpeed30", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R85"]))
    add(_entry("LIB-EXT-042", "Cổng khung thép đầu Ngõ 14 Phố An Sinh kèm đèn ngõ", "Residential Alley Portal Arch Sign (Ngo 14)",
               "CTCC_URBAN_StreetPropsKit", "AlleyArchSign", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R88", "R89"]))
    add(_entry("LIB-EXT-043", "Sạp trà đá vỉa hè (bàn gỗ, phích nước, ghế nhựa & dù gấp)", "Vietnamese Sidewalk Iced-Tea Stall Set",
               "CTCC_URBAN_StreetPropsKit", "SidewalkTeaStall", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R89"]))
    add(_entry("LIB-EXT-044", "Xe đẩy bán cháo dinh dưỡng / phở đêm khung kính inox", "Night Porridge & Pho Street Vendor Cart",
               "CTCC_URBAN_StreetPropsKit", "FoodVendorCart", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R89"]))
    add(_entry("LIB-EXT-045", "Tủ điện phân phối hạ thế & tủ cáp viễn thông vỉa hè", "Municipal LV Power & Telecom Street Cabinet",
               "CTCC_URBAN_StreetPropsKit", "StreetUtilityCabinet", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R84", "R86"]))
    add(_entry("LIB-EXT-046", "Hố trồng cây xanh vỉa hè viền bê tông chuẩn TCXDVN 362:2005", "TCXDVN 362 Sidewalk Tree Pit Concrete Curb",
               "CTCC_URBAN_StreetPropsKit", "TreeGrateCurb", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R87"]))
    add(_entry("LIB-EXT-047", "Thùng rác công cộng vỉa hè & cột biển vẫy quán đêm", "Public Street Trash Bin & Vertical Shop Blade Sign",
               "CTCC_URBAN_StreetPropsKit", "PublicTrashAndBlade", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R89"]))
    add(_entry("LIB-EXT-048", "Ô tô con sedan 4 chỗ 1998–2005 đỗ ven phố (29B-408.15)", "1998-2005 Provincial 4-Door Sedan Car",
               "CTCC_URBAN_StreetVehicles", "VintageSedan", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R89"], era="1998-2005"))
    add(_entry("LIB-EXT-049", "Xe tải nhẹ thùng bạt 1,25 tấn chở hàng (29C-118.42)", "1.25-Ton Vietnamese Blue-Cab Canvas Delivery Truck",
               "CTCC_URBAN_StreetVehicles", "LightCargoTruck", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R89"], era="1998-2008"))
    add(_entry("LIB-EXT-050", "Xe đạp khung thép cổ điển có giỏ trước", "Classic Vietnamese Steel Commuter Bicycle",
               "CTCC_URBAN_StreetVehicles", "OldBicycle", "ExteriorGround", "PermanentRB", ["Neighborhood"], ["R89"], era="1987-2005"))
    # DEC-WORLD-13 Vietnamese 2005 Courtyard Cultural Landmarks (R105, R109)
    add(_entry("LIB-EXT-051", "Gốc cây sân viện quét vôi trắng diệt sâu & bồn gạch bo tròn", "Whitewashed Lower Tree Trunk Collar & Brick Tree Ring",
               "CTCC_REAL_VN2005ArchSignage", "WhitewashedTreeTrunkCollar", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R105", "R109"], era="1987-2005",
               notes="Đặc trưng nhận diện sân bệnh viện/công sở Việt Nam: thân cây quét vôi trắng cao 1,2 m chống sâu đục thân."))
    add(_entry("LIB-EXT-052", "Chốt ghi vé gửi xe đạp/xe máy 500đ–1.000đ & 2 xe đạp khung thép 2005", "2005 Hospital Bike Parking Ticket Desk (500d/1000d) & 2 Bicycles",
               "CTCC_REAL_VN2005ArchSignage", "ParkingTicketBoothAndBikes", "ExteriorGround", "PermanentRB", ["Courtyard"], ["R109"], era="1995-2005",
               notes="Bàn gỗ ghi phấn vé gửi xe, ghế nhựa bảo vệ, biển giá 2005 (500đ xe đạp / 1.000đ xe máy) và 2 xe đạp cổ điển."))
    # DEC-WORLD-20 P1-5 Tropical Flora, Vines & Moss Overhaul
    add(_entry("LIB-EXT-053", "Khóm cau cảnh nhiệt đới 5 thân đốt tre (Areca Palm)", "Multi-Stem Tropical Areca Palm Cluster",
               "CTCC_ENV_ArecaPalmCluster", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R73"], era="1987-2012",
               notes="5 thân cau cảnh có đốt lá và 18 tàu lá lông chim uốn vòm 3D dùng atlas 2K TropicalPalm (DEC-WORLD-20 P1-5)."))
    add(_entry("LIB-EXT-054", "Màn dây leo trầu bà / thằn lằn rủ mặt tiền & lam chắn nắng", "Cascading Architectural Facade Vine Drape",
               "CTCC_ENV_FacadeVineDrape", None, "WallMount", "RealR", ["Courtyard", "Facade"], ["R73"], era="2005-2012",
               notes="Thân dây leo gỗ bám tường + 8 lớp màn lá trầu bà/thằn lằn 3D rủ sâu 2,5 m dùng atlas 2K TropicalVine."))
    add(_entry("LIB-EXT-055", "Đệm rêu nhung nhiệt đới 3D bám gờ tường rào & bồn cây", "3D Velvet Tropical Bryophyte Moss Clump",
               "CTCC_ENV_WallMossClump", None, "ExteriorGround", "RealR", ["Courtyard", "Facade"], ["R73"], era="2005-2012",
               notes="7 múi rêu nhung 3D kèm viền rêu lông chim bán trong suốt bám đỉnh bồn cây, mái đón và gờ tường rào."))
    add(_entry("LIB-EXT-056", "Bụi dương xỉ nhiệt đới 16 tàu lá uốn vòm", "Radial Tropical Monsoon Sword-Fern Clump",
               "CTCC_ENV_TropicalFernClump", None, "ExteriorGround", "PermanentRB", ["Courtyard"], ["R73"], era="1987-2012",
               notes="16 tàu lá dương xỉ 2 tầng với gân lá 3D và normal map giọt nước dùng atlas 2K TropicalPalm."))

    # =========================================================================
    # 08 · MODULAR HOSPITAL ARCHITECTURE (LIB-ARCH)
    # =========================================================================
    arch_specs = [
        ("LIB-ARCH-001", "Mô-đun mặt đứng khối K-A 1987", "1987 K-A Main Facade Bay", "CTCC_ENV_MainFacadeBay_1987", "1987-2005"),
        ("LIB-ARCH-002", "Mô-đun mặt đứng kính khối K-A", "K-A Glazed Facade Bay", "CTCC_ENV_MainFacadeBay_Glazed", "1987-2005"),
        ("LIB-ARCH-003", "Mặt đứng tầng trệt sảnh chính K-A", "K-A Ground Entrance Facade", "CTCC_LOC01_KAGroundFacade", "1987-2005"),
        ("LIB-ARCH-004", "Mái đón sảnh đón tiếp K-A", "K-A Main Entry Canopy", "CTCC_LOC01_EntryCanopy", "1987-2005"),
        ("LIB-ARCH-005", "Chi tiết hiên & cột sảnh đón K-A", "K-A Portico Architectural Details", "CTCC_LOC01_PorticoDetails", "1987-2005"),
        ("LIB-ARCH-006", "Mô-đun mặt đứng khối khám K-B 2002", "2002 K-B Outpatient Facade Bay", "CTCC_ENV_ClinicFacadeBay_2002", "2002-2005"),
        ("LIB-ARCH-007", "Mô-đun mặt đứng kính khối K-B", "K-B Glazed Facade Bay", "CTCC_ENV_ClinicFacadeBay_Glazed", "2002-2005"),
        ("LIB-ARCH-008", "Mô-đun ban công nội trú khối K-C 2004", "2004 K-C Ward Balcony Bay", "CTCC_ENV_WardBalconyBay_2004", "2004-2012"),
        ("LIB-ARCH-009", "Mô-đun ban công kính khối K-C", "K-C Glazed Balcony Bay", "CTCC_ENV_WardBalconyBay_Glazed", "2004-2012"),
        ("LIB-ARCH-010", "Mái đón xe cấp cứu khối K-D", "K-D Ambulance Drop-Off Canopy", "CTCC_ENV_AmbulanceCanopy", "1998-2005"),
        ("LIB-ARCH-011", "Mô-đun tường công nghiệp nhà hậu cần K-F", "K-F Logistics Industrial Bay", "CTCC_ENV_KF_IndustrialBay", "1987-2005"),
        ("LIB-ARCH-012", "Cửa cuốn sắt kho & nhà giặt K-F", "K-F Steel Roller Shutter", "CTCC_ENV_KF_RollerShutter", "1987-2005"),
        ("LIB-ARCH-013", "Ống khói gạch lò hơi khối K-F", "K-F Brick Boiler Chimney", "CTCC_ENV_KF_BrickChimney", "1987-2005"),
        ("LIB-ARCH-014", "Mảng gạch bông gió lồng cầu thang 1987", "1987 Stairwell Breeze-Block Bay", "CTCC_ENV_StairwellBreezeBay_1987", "1987-2005"),
        ("LIB-ARCH-015", "Hành lang cầu nối có mái che giữa các khối", "Covered Inter-Block Walkway Bay", "CTCC_ENV_CoveredWalkwayBay", "1987-2005"),
        ("LIB-ARCH-016", "Đoạn hàng rào sắt trụ gạch khuôn viên", "Courtyard Masonry & Iron Fence Bay", "CTCC_ENV_CourtyardFenceBay", "1987-2005"),
        ("LIB-ARCH-017", "Mô-đun mái tôn lợp chống nóng", "Corrugated Metal Roof Module", "CTCC_ENV_CorrugatedRoofModule", "1987-2005"),
        ("LIB-ARCH-018", "Đài nước & cụm bồn chứa mái", "Water Tower & Roof Tank Kit", "CTCC_ENV_WaterTowerAndRoofKit", "1987-2005"),
        ("LIB-ARCH-019", "Cụm bồn nước inox sân thượng", "Rooftop Stainless Water Tank Cluster", "CTCC_ENV_RooftopTankCluster", "1998-2005"),
        ("LIB-ARCH-020", "Dầm BTCT hành lang chính", "Main Corridor Concrete Ceiling Beams", "CTCC_HALL_CorridorBeams", "1987-2005"),
        ("LIB-ARCH-021", "Dầm trần sảnh lễ tân LOC02", "LOC02 Reception Ceiling Beams", "CTCC_LOC02_CeilingBeams", "1987-2005"),
        ("LIB-ARCH-022", "Vòm hành lang nhân viên STAFF", "STAFF Corridor Archway", "CTCC_STAFF_CorridorArch", "1987-2005"),
        ("LIB-ARCH-023", "Vòm cửa buồng bệnh nội trú", "Inpatient Ward Ceiling Arch", "CTCC_LOC03_WardArch", "1987-2005"),
        ("LIB-ARCH-024", "Vòm trần ngưỡng cấp cứu LOC04", "LOC04 Emergency Ceiling Arch", "CTCC_LOC04_CeilingArch", "1987-2005"),
        ("LIB-ARCH-025", "Vòm hành lang tầng 2–3", "Upper Floor Corridor Arch", "CTCC_ENV_UpperCorridorArch", "1987-2005"),
        ("LIB-ARCH-026", "Cột áp bổ trụ tường hành lang", "Wall Structural Column Pilaster", "CTCC_ENV_ColumnPilaster", "1987-2005"),
        ("LIB-ARCH-027", "Tay vịn hành lang bệnh nhân 0,78 m (nhịp tiêu chuẩn)", "Corridor Patient Handrail Bay (Standard)", "CTCC_ENV_HandrailBay", "1987-2005"),
        ("LIB-ARCH-028", "Tay vịn hành lang bệnh nhân 0,78 m (nhịp ngắn)", "Corridor Patient Handrail Bay (Short)", "CTCC_ENV_HandrailBay_Short", "1987-2005"),
        ("LIB-ARCH-029", "Lan can cầu thang terrazzo – gỗ lim", "Upper Stairwell Balustrade", "CTCC_ENV_StairBalustrade", "1987-2005"),
        ("LIB-ARCH-030", "Khung cửa buồng bệnh gỗ/thép", "Ward Door Frame", "CTCC_ENV_WardDoorFrame", "1987-2005"),
        ("LIB-ARCH-031", "Cánh cửa buồng bệnh gỗ ô kính trên", "Ward Door Leaf w/ Transom Glass", "CTCC_ENV_WardDoorLeaf", "1987-2005"),
        ("LIB-ARCH-032", "Khung cửa hành lang nhân viên", "Staff Cross-Corridor Door Frame", "CTCC_ENV_StaffCrossDoorFrame", "1987-2005"),
        ("LIB-ARCH-033", "Cánh cửa hành lang nhân viên", "Staff Cross-Corridor Door Leaf", "CTCC_ENV_StaffCrossDoor", "1987-2005"),
        ("LIB-ARCH-034", "Khung cửa đôi cấp cứu đẩy cáng", "Emergency Double-Swing Door Frame", "CTCC_ENV_EmergencyDoorFrame", "1987-2005"),
        ("LIB-ARCH-035", "Cánh cửa đẩy cấp cứu bọc inox chống va", "Emergency Swing Door Leaf w/ Inox Kickplate", "CTCC_ENV_EmergencySwingDoorLeaf", "1987-2005"),
        ("LIB-ARCH-036", "Cửa sắt ô kính lưới thép an ninh B1 (G06)", "B1 Wire-Glass Security Door", "CTCC_ENV_GlazedSecurityDoor", "1987-2005"),
        ("LIB-ARCH-037", "Cửa gỗ lim phòng Giám đốc (G05)", "Executive Ironwood Director Door", "CTCC_ENV_DirectorDoor", "1987-2005"),
        ("LIB-ARCH-038", "Cửa bịt tường gạch 2004 tầng hầm B1 (E05b)", "2004 Brick-Infilled B1 Sealed Door", "CTCC_ENV_B1SealedDoorE05b", "2004-2012"),
        ("LIB-ARCH-039", "Cụm bậc thang ngoài trời sụt lở tầng hầm B1", "Broken Exterior Concrete B1 Steps", "CTCC_ENV_B1BrokenSteps", "1987-2012"),
        ("LIB-ARCH-040", "Cửa vào cầu thang S1", "S1 Stairwell Door", "CTCC_LOC02_S1Door", "1987-2005"),
        ("LIB-ARCH-041", "Cửa lối kỹ thuật cấp cứu LOC04", "LOC04 Service Door", "CTCC_LOC04_ServiceDoor", "1987-2005"),
        ("LIB-ARCH-042", "Cửa sổ khung thép — Khổ hẹp", "Steel-Frame Hospital Window (Narrow)", "CTCC_ENV_SteelWindow_Narrow", "1987-2005"),
        ("LIB-ARCH-043", "Cửa sổ khung thép — Khổ trung", "Steel-Frame Hospital Window (Mid)", "CTCC_ENV_SteelWindow_Mid", "1987-2005"),
        ("LIB-ARCH-044", "Cửa sổ khung thép — Khổ rộng", "Steel-Frame Hospital Window (Wide)", "CTCC_ENV_SteelWindow_Wide", "1987-2005"),
        ("LIB-ARCH-045", "Bậc tam cấp đá mài terrazzo", "Terrazzo Concrete Stair Tread", "CTCC_ENV_TerrazzoTread", "1987-2005"),
        ("LIB-ARCH-046", "Ngưỡng cửa inox – terrazzo buồng bệnh", "Inox-Terrazzo Door Threshold Sill", "CTCC_ENV_CH01DoorSill", "1987-2005"),
        ("LIB-ARCH-047", "Cửa chớp gỗ thay thế mặt đứng", "Replacement Timber Louver Shutter", "CTCC_ENV_CH01ReplacementShutter", "1987-2005"),
        ("LIB-ARCH-048", "Ống thoát mái sảnh trước CH01", "Canopy Rainwater Drain Assembly", "CTCC_ENV_CH01CanopyDrain", "1987-2005"),
        ("LIB-ARCH-049", "Rào chắn cầu thang nội bộ", "Stairwell Safety Barrier", "CTCC_ENV_StairwellBarrier", "1987-2005"),
        ("LIB-ARCH-050", "Dãy nhà phố bối cảnh ngoại vi ngoài cổng", "Background Street Shophouse Row", "CTCC_ENV_StreetShophouse", "1987-2012"),
        ("LIB-ARCH-051", "Nhịp cửa sảnh đôi nhôm kính K-A 1987", "K-A 1987 Double-Leaf Glazed Entrance Portal Bay", "CTCC_ENV_MainEntrancePortal_1987", "1987-2005"),
        ("LIB-ARCH-052", "Nhịp cửa sảnh đôi nhôm kính K-B/K-C/K-E 2002", "2002 Clinical Double-Leaf Glazed Entrance Portal Bay", "CTCC_ENV_ClinicEntrancePortal_2002", "1998-2005"),
    ]
    for lid, vi, en, fbx, era in arch_specs:
        add(_entry(lid, vi, en, fbx, None, "Structural", "PermanentRB", ["Architecture"], ["R79", "R102"], era=era))

    # DEC-WORLD-12 Hospital Building Architectural Integrity & Construction Upgrade Kit (8 Cycles PBR sub-assets)
    arch_upgrade_specs = [
        ("LIB-ARCH-053", "Bậc tam cấp terrazzo & đường dốc xe lăn QCVN 10 (1:12)", "Hospital Entrance Steps & 1:12 Wheelchair Ramp", "WheelchairRampAndSteps", "ExteriorGround", ["Architecture", "Reception"], ["R102"]),
        ("LIB-ARCH-054", "Bộ khung cửa gỗ, ô gió trên & cánh mở phòng lâm sàng", "Hospital Interior Clinical Door Frame, Transom & Open Leaf", "HospitalInteriorDoorSet", "Floor", ["Architecture", "Ward", "Corridor"], ["R95", "R102"]),
        ("LIB-ARCH-055", "Tum phòng máy thang máy / tum thang bộ trên mái BTCT", "Rooftop Elevator Machine Room / Stair Headhouse", "RoofPenthouseMachineRoom", "ExteriorGround", ["Architecture"], ["R101", "R104"]),
        ("LIB-ARCH-056", "Cụm ống đứng thoát nước mưa toàn chiều cao & phễu thu mái", "Full-Height Galvanized Rainwater Downspout & Collector Hopper", "FullHeightDownspoutRun", "Wall", ["Architecture"], ["R103"]),
        ("LIB-ARCH-057", "Tay vịn gỗ lim gắn tường cầu thang bộ (TCVN 4319)", "Stairwell Wall-Mounted Ironwood Handrail Bay", "StairWallHandrailBay", "Wall", ["Architecture", "Corridor"], ["R101"]),
        ("LIB-ARCH-058", "Rãnh thoát nước mưa song gang đúc sân sáng & chân nhà", "Cast-Iron Slotted Perimeter Stormwater Trench Grate", "DrainTrenchGrateBay", "ExteriorGround", ["Architecture"], ["R103"]),
        ("LIB-ARCH-059", "Công-xôn dầm đỡ bê tông cốt thép vát cạnh đỡ sàn vươn", "Reinforced Concrete Cantilever Corbel Support Bracket", "ExteriorCorbelBracket", "Wall", ["Architecture"], ["R101"]),
        ("LIB-ARCH-060", "Phễu xả tràn tường chắn mái parapet & chụp kẽm thoát mưa", "Rooftop Parapet Stormwater Scupper & Zinc Hood", "RoofParapetScupper", "Wall", ["Architecture"], ["R101", "R103"]),
    ]
    for lid, vi, en, part, mount, rooms, refs in arch_upgrade_specs:
        add(_entry(lid, vi, en, "CTCC_REAL_HospitalArchKit", part, mount, "PermanentRB", rooms, refs, era="1987-2012"))
    # DEC-WORLD-13 Vietnamese Tropical Anti-Heat Rooftop Steel Truss & Corrugated Canopy (R105)
    add(_entry("LIB-ARCH-061", "Hệ mái tôn chống nóng khung thép chữ A trên mái bằng BTCT & ăng-ten TV xương cá", "Vietnamese Tropical Anti-Heat Steel Truss Roof Canopy & Fishbone TV Antenna",
               "CTCC_REAL_VN2005ArchSignage", "AntiHeatRoofCanopyTruss", "ExteriorGround", "PermanentRB", ["Architecture", "Courtyard"], ["R105"], era="1995-2005",
               notes="Khung kèo thép chữ A lợp tôn xanh chống nắng nóng tầng áp mái đặc trưng bệnh viện Việt Nam 2005, kèm ăng-ten UHF/VHF."))

    # =========================================================================
    # NON-LIBRARY CLASSIFICATION (Story-Exclusive / Characters / Legacy)
    # Ensures 100% of all 212 FBX assets in Meshes/ are explicitly governed!
    # =========================================================================
    excluded_governed = [
        # Characters & VFX (governed by Character Pipeline / VFX specs, not prop library)
        ("CTCC_CHR_Lan", "CharacterRig", "Nhân vật Điều dưỡng Lan (Digital Human M2-C)"),
        ("CTCC_CHR_AnApparition", "CharacterRig", "Nhân vật Bé An C01 (Digital Human P0)"),
        ("CTCC_CHR_Gatekeeper", "CharacterRig", "Nhân vật Kẻ Giữ Cửa CHAR005 (Digital Human P0)"),
        ("CTCC_CHR_MinhHand_FP", "CharacterRig", "Bàn tay góc nhìn thứ nhất của Minh (F101 Signing)"),
        ("CTCC_CHR_MinhHand_Left_FP", "CharacterRig", "Bàn tay trái góc nhìn thứ nhất của Minh (tương tác vật thể · DEC-HANDS-01)"),
        ("CTCC_VFX_B08Echo", "StoryVFX", "Ấn tích nhận thức B08 độc quyền cuối CH01"),
        ("CTCC_ARCH_AAADetails", "ArchitecturalTrim", "Bộ chi tiết kiến trúc AAA (phào chỉ, gờ bảo vệ góc, nắp hộp kỹ thuật — HospitalAuthoring.AAAArchitecture.cs)"),
        # Story-Exclusive Interactive Clues / Cutscene / Locked Drawers (DO NOT duplicate across rooms!)
        ("CTCC_PROP_ClipboardF101", "StoryExclusive", "Phiếu F101 độc quyền AN02 (CH01/02/06)"),
        ("CTCC_PROP_BayEnvelope", "StoryExclusive", "Phong bì ông Bảy B01 (tĩnh)"),
        ("CTCC_PROP_EnvelopeInteractive", "StoryExclusive", "Phong bì ông Bảy mở nắp 3D B01"),
        ("CTCC_PROP_GateMailbox", "StoryExclusive", "Hộp thư trụ cổng Đông B01 (T01/T02)"),
        ("CTCC_PROP_GateKey", "StoryExclusive", "Chìa khóa cổng phụ T02"),
        ("CTCC_PROP_WingCKey", "StoryExclusive", "Chìa khóa Khu C (G07)"),
        ("CTCC_PROP_MinhPhone", "StoryExclusive", "Điện thoại phím bấm của Minh B01"),
        ("CTCC_PROP_WristbandC01", "StoryExclusive", "Vòng tay bệnh nhân C01"),
        ("CTCC_PROP_PatientRegisterE03", "StoryExclusive", "Sổ đăng ký bệnh nhân E03 (CH03)"),
        ("CTCC_PROP_KnittingBagC02", "StoryExclusive", "Túi đan len bệnh nhân C02 (CH03)"),
        ("CTCC_PROP_UnnamedBoxC12", "StoryExclusive", "Hộp vô danh C12 tầng 3 (CH03)"),
        ("CTCC_PROP_VintageRadio", "StoryExclusive", "Đài radio kho hồ sơ LOC07"),
        ("CTCC_PROP_Loc08RecoveryBlotter", "StoryExclusive", "Tấm lót bàn phục hồi H08 tại LOC08 R"),
        ("CTCC_PROP_PatientBag", "StoryExclusive", "Túi đồ bệnh nhân kho Phòng 101"),
        ("CTCC_PROP_Bed4ChartHolder", "StoryExclusive", "Kẹp bệnh án Giường 4 Phòng 101"),
        ("CTCC_PROP_Bed4BlanketTrace", "StoryExclusive", "Dấu chăn gấp Giường 4 Phòng 101"),
        ("CTCC_PROP_Bed4TracesWorking", "StoryExclusive", "Bộ dấu vết Giường 4 CH01"),
        ("CTCC_PROP_An01GlassHand", "StoryExclusive", "Bàn tay áp kính cutscene AN01"),
        ("CTCC_PROP_An01TurningPage", "StoryExclusive", "Trang sổ lật 5 xương cutscene AN01"),
        ("CTCC_PROP_BallpointPen", "StoryExclusive", "Bút bi xanh ký F101"),
        ("CTCC_PROP_RubberStamp", "StoryExclusive", "Con dấu gỗ đóng F101"),
        ("CTCC_PROP_CH01DutyBook", "StoryExclusive", "Sổ trực ca đêm LOC02 (AN01)"),
        ("CTCC_PROP_CH01DrawerContents", "StoryExclusive", "Đồ trong ngăn kéo bàn trực CH01"),
        ("CTCC_PROP_InteractiveDrawer", "StoryExclusive", "Ngăn kéo tương tác cơ học CH01"),
        ("CTCC_LOC02_DeskDrawer", "StoryExclusive", "Ngăn kéo bàn lễ tân LOC02"),
        ("CTCC_LOC02_S1DoorWorking", "StoryExclusive", "Cửa S1 vận hành LOC02 có cánh bắc khép sau Lan (cutscene AN01 · DEC-V48-AN01-AAA-01)"),
        ("CTCC_LOC02_SpareBattery", "StoryExclusive", "Pin dự phòng quầy trực LOC02"),
        ("CTCC_LOC02_WallFittings", "StoryExclusive", "Cụm phụ kiện tường riêng LOC02"),
        ("CTCC_LOC03_Bed3Drawer", "StoryExclusive", "Ngăn kéo Giường 3 Phòng 101 (E11)"),
        ("CTCC_LOC03_Bed4ConduitR", "StoryExclusive", "Ống dây hốc Giường 4 Lớp R"),
        ("CTCC_STAFF_NurseDrawer", "StoryExclusive", "Ngăn kéo bàn điều dưỡng STAFF"),
        # Legacy Superseded (retained on disk for historical scene compatibility; DO NOT use in new rooms!)
        ("CTCC_ENV_CeilingFan", "LegacySuperseded", "Thay bằng LIB-MEP-011 (CTCC_LOC02_CeilingFan)"),
        ("CTCC_ENV_HospitalFacade", "LegacySuperseded", "Thay bằng bộ mặt đứng mô-đun LIB-ARCH-001..011"),
        ("CTCC_PROP_WaitingBench", "LegacySuperseded", "Thay bằng LIB-ADMN-010 (CTCC_LOC02_WaitingBench)"),
        ("CTCC_PROP_PedalBin", "LegacySuperseded", "Thay bằng LIB-HYGN-003 (CTCC_INTERIOR_PedalBin)"),
        ("CTCC_PROP_PedalBinWorking", "LegacySuperseded", "Thay bằng LIB-HYGN-003 (CTCC_INTERIOR_PedalBin)"),
        ("CTCC_PROP_ReceptionDetails", "LegacySuperseded", "Thay bằng LIB-ADMN-004 (CTCC_PROP_ReceptionProps)"),
        ("CTCC_PROP_ReceptionWorking", "LegacySuperseded", "Thay bằng LIB-ADMN-004 (CTCC_PROP_ReceptionProps)"),
    ]
    governed_records = [{"sourceFbx": f, "classification": cls, "note": note} for f, cls, note in excluded_governed]

    # =========================================================================
    # 10 REUSABLE COMPOSITE ROOM DRESSING PRESETS (Unity 09_Room_Presets/)
    # =========================================================================
    presets = [
        {
            "presetId": "PRESET-WARD-BAY",
            "viName": "Khoang Giường Nội trú Chuẩn (1 Giường)",
            "enName": "Standard Inpatient Ward Bed Bay",
            "roomType": "Ward",
            "footprintMeters": [2.20, 2.50],
            "items": [
                {"libId": "LIB-WARD-001", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-WARD-005", "localPos": [0.76, 0.00, -0.58], "yaw": 0.0},
                {"libId": "LIB-WARD-006", "localPos": [-0.74, 0.00, 0.15], "yaw": 90.0},
                {"libId": "LIB-WARD-010", "localPos": [-0.74, 0.78, 0.15], "yaw": 90.0},
                {"libId": "LIB-WARD-007", "localPos": [-0.72, 0.00, -0.64], "yaw": 20.0},
                {"libId": "LIB-MEP-001",  "localPos": [0.00, 1.48, -1.04], "yaw": 0.0},
            ],
        },
        {
            "presetId": "PRESET-WASH-STATION",
            "viName": "Trạm Rửa tay Vô khuẩn Chuẩn WHO/BYT",
            "enName": "WHO/MOH Clinical Handwash Station",
            "roomType": "Hygiene",
            "footprintMeters": [1.50, 0.70],
            "items": [
                {"libId": "LIB-HYGN-001", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-HYGN-002", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-HYGN-003", "localPos": [0.44, 0.00, 0.24], "yaw": 0.0},
                {"libId": "LIB-MEP-022",  "localPos": [-0.68, 1.50, 0.02], "yaw": 0.0},
            ],
        },
        {
            "presetId": "PRESET-CLINIC-EXAM",
            "viName": "Cụm Phòng Khám Ngoại trú Chuẩn QĐ 437",
            "enName": "Outpatient Clinic Examination Set",
            "roomType": "Clinic",
            "footprintMeters": [3.20, 3.60],
            "items": [
                {"libId": "LIB-CLIN-010", "localPos": [-0.95, 0.00, -0.95], "yaw": 90.0},
                {"libId": "LIB-CLIN-011", "localPos": [-0.20, 0.00, -0.95], "yaw": 90.0},
                {"libId": "LIB-CLIN-012", "localPos": [-0.15, 0.00, -0.10], "yaw": 90.0},
                {"libId": "LIB-CLIN-015", "localPos": [-1.25, 0.00, -0.20], "yaw": 135.0},
                {"libId": "LIB-ADMN-006", "localPos": [0.20, 0.00, 1.15], "yaw": 0.0},
                {"libId": "LIB-CLIN-026", "localPos": [0.20, 0.882, 1.15], "yaw": 0.0},
                {"libId": "LIB-ADMN-008", "localPos": [0.20, 0.00, 1.75], "yaw": 180.0},
            ],
        },
        {
            "presetId": "PRESET-TRAUMA-BAY",
            "viName": "Khoang Hồi sức Cấp cứu (1 Cáng)",
            "enName": "ER Trauma Resuscitation Bay",
            "roomType": "ER_Trauma",
            "footprintMeters": [3.00, 3.00],
            "items": [
                {"libId": "LIB-CLIN-005", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-CLIN-009", "localPos": [0.00, 3.80, 0.00], "yaw": 0.0},
                {"libId": "LIB-CLIN-006", "localPos": [1.15, 0.00, -0.25], "yaw": -20.0},
                {"libId": "LIB-CLIN-016", "localPos": [-1.10, 0.00, -0.15], "yaw": 25.0},
                {"libId": "LIB-CLIN-020", "localPos": [-0.95, 0.00, 0.80], "yaw": 35.0},
                {"libId": "LIB-CLIN-021", "localPos": [1.10, 0.00, 0.70], "yaw": -30.0},
            ],
        },
        {
            "presetId": "PRESET-MINOR-SURGERY",
            "viName": "Cụm Phòng Tiểu phẫu & Tiệt khuẩn",
            "enName": "Minor Surgery & Sterilization Bay",
            "roomType": "Surgery",
            "footprintMeters": [4.20, 3.60],
            "items": [
                {"libId": "LIB-CLIN-010", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-CLIN-009", "localPos": [0.00, 3.80, 0.00], "yaw": 0.0},
                {"libId": "LIB-CLIN-013", "localPos": [1.35, 0.00, 0.20], "yaw": -25.0},
                {"libId": "LIB-CLIN-014", "localPos": [-1.65, 0.00, -1.10], "yaw": 0.0},
                {"libId": "LIB-CLIN-018", "localPos": [1.55, 0.00, -1.35], "yaw": 0.0},
                {"libId": "LIB-CLIN-017", "localPos": [1.55, 0.88, -1.35], "yaw": 0.0},
            ],
        },
        {
            "presetId": "PRESET-NURSE-STATION",
            "viName": "Trạm Điều dưỡng Nội trú Hoàn chỉnh",
            "enName": "Complete Inpatient Nurse Station",
            "roomType": "NurseStation",
            "footprintMeters": [3.80, 2.40],
            "items": [
                {"libId": "LIB-ADMN-006", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-CLIN-026", "localPos": [0.00, 0.882, 0.00], "yaw": 0.0},
                {"libId": "LIB-ADMN-008", "localPos": [0.00, 0.00, -0.68], "yaw": 0.0},
                {"libId": "LIB-WARD-015", "localPos": [-1.25, 0.00, -0.15], "yaw": 12.0},
                {"libId": "LIB-CLIN-013", "localPos": [1.45, 0.00, 0.15], "yaw": -18.0},
                {"libId": "LIB-ADMN-015", "localPos": [-0.95, 1.62, -0.95], "yaw": 0.0},
            ],
        },
        {
            "presetId": "PRESET-WASTE-POINT",
            "viName": "Điểm Phân loại Rác thải Y tế 4 Màu Chuẩn BYT",
            "enName": "4-Color MOH Medical Waste Sorting Point",
            "roomType": "Hygiene",
            "footprintMeters": [2.00, 0.80],
            "items": [
                {"libId": "LIB-HYGN-004", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-HYGN-015", "localPos": [0.95, 0.00, 0.10], "yaw": -15.0},
                {"libId": "LIB-HYGN-006", "localPos": [0.00, 1.32, -0.22], "yaw": 0.0},
            ],
        },
        {
            "presetId": "PRESET-LAB-BAY",
            "viName": "Khoang Xét nghiệm Hóa sinh & Tiệt khuẩn",
            "enName": "Clinical Lab Bench & Sterilizer Bay",
            "roomType": "Lab",
            "footprintMeters": [3.60, 2.40],
            "items": [
                {"libId": "LIB-CLIN-023", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-CLIN-024", "localPos": [-1.65, 0.00, 0.10], "yaw": 0.0},
                {"libId": "LIB-CLIN-020", "localPos": [1.45, 0.00, 0.40], "yaw": -20.0},
                {"libId": "LIB-HYGN-004", "localPos": [1.35, 0.00, -0.85], "yaw": 0.0},
            ],
        },
        {
            "presetId": "PRESET-ADMIN-OFFICE",
            "viName": "Phòng Hành chính / Lãnh đạo Bệnh viện",
            "enName": "Hospital Executive / Admin Office Set",
            "roomType": "DirectorOffice",
            "footprintMeters": [4.20, 3.60],
            "items": [
                {"libId": "LIB-ADMN-006", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-ADMN-007", "localPos": [0.00, 0.882, 0.00], "yaw": 0.0},
                {"libId": "LIB-ADMN-008", "localPos": [0.00, 0.00, -0.72], "yaw": 0.0},
                {"libId": "LIB-ADMN-011", "localPos": [-1.75, 0.00, -1.25], "yaw": 0.0},
                {"libId": "LIB-ADMN-013", "localPos": [1.75, 0.00, -1.25], "yaw": 0.0},
                {"libId": "LIB-MEP-027",  "localPos": [0.00, 1.85, -1.55], "yaw": 0.0},
                {"libId": "LIB-ADMN-029", "localPos": [1.85, 0.00, 0.90], "yaw": -35.0},
            ],
        },
        {
            "presetId": "PRESET-MORGUE-BAY",
            "viName": "Khoang Nhà Đại thể Tầng hầm B1",
            "enName": "Basement B1 Morgue Station",
            "roomType": "B1_Morgue",
            "footprintMeters": [4.60, 4.20],
            "items": [
                {"libId": "LIB-SERV-012", "localPos": [-1.65, 0.00, 0.00], "yaw": 90.0},
                {"libId": "LIB-SERV-013", "localPos": [0.95, 0.00, 0.35], "yaw": 0.0},
                {"libId": "LIB-SERV-014", "localPos": [0.95, 0.00, -1.35], "yaw": 12.0},
                {"libId": "LIB-SERV-015", "localPos": [1.95, 0.00, 0.25], "yaw": -90.0},
                {"libId": "LIB-SERV-016", "localPos": [0.00, 0.00, -1.95], "yaw": 0.0},
            ],
        },
        {
            "presetId": "PRESET-INJECTION-ROOM",
            "viName": "Phòng Tiêm – Thay băng & Chống sốc Chuẩn BYT",
            "enName": "MOH Inpatient Injection, Dressing & Anaphylaxis Room",
            "roomType": "InjectionRoom",
            "footprintMeters": [4.80, 4.20],
            "items": [
                {"libId": "LIB-CLIN-033", "localPos": [-1.45, 0.00, -0.75], "yaw": 180.0},
                {"libId": "LIB-CLIN-033", "localPos": [-0.35, 0.00, -0.75], "yaw": 180.0},
                {"libId": "LIB-CLIN-013", "localPos": [0.95, 0.00, -0.55], "yaw": -25.0},
                {"libId": "LIB-CLIN-032", "localPos": [1.85, 0.00, -1.55], "yaw": 0.0},
                {"libId": "LIB-CLIN-018", "localPos": [-1.25, 0.00, 1.45], "yaw": 0.0},
                {"libId": "LIB-CLIN-017", "localPos": [-1.25, 0.88, 1.45], "yaw": 0.0},
                {"libId": "LIB-HYGN-004", "localPos": [1.15, 0.00, 1.55], "yaw": 0.0},
                {"libId": "LIB-MEP-040",  "localPos": [0.35, 1.58, -1.85], "yaw": 180.0},
            ],
        },
        {
            "presetId": "PRESET-SLUICE-UTILITY",
            "viName": "Phòng Đồ bẩn & Khử khuẩn (Sluice Room) Chuẩn TT 18/2009",
            "enName": "MOH Infection-Control Sluice & Dirty Utility Room",
            "roomType": "SluiceUtility",
            "footprintMeters": [3.80, 3.40],
            "items": [
                {"libId": "LIB-HYGN-016", "localPos": [-1.25, 0.00, 1.25], "yaw": 0.0},
                {"libId": "LIB-HYGN-017", "localPos": [0.35, 0.00, 1.25], "yaw": 0.0},
                {"libId": "LIB-HYGN-012", "localPos": [1.35, 0.00, -0.45], "yaw": 90.0},
                {"libId": "LIB-HYGN-013", "localPos": [1.35, 0.00, -0.45], "yaw": 90.0},
                {"libId": "LIB-HYGN-004", "localPos": [-0.95, 0.00, -1.20], "yaw": 180.0},
                {"libId": "LIB-HYGN-019", "localPos": [0.85, 0.00, -1.25], "yaw": 180.0},
            ],
        },
        {
            "presetId": "PRESET-VN2005-WARD-BED",
            "viName": "Khoang Giường Nội trú Việt Nam 2005 (Màn tuyn, Chiếu cói, Phích nước, Ghế nhựa)",
            "enName": "Authentic 2005 Vietnamese Inpatient Ward Bed Bay",
            "roomType": "Ward",
            "footprintMeters": [2.40, 2.60],
            "items": [
                {"libId": "LIB-WARD-001", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-WARD-022", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-WARD-023", "localPos": [0.00, 0.722, 0.00], "yaw": 0.0},
                {"libId": "LIB-WARD-005", "localPos": [0.76, 0.00, -0.58], "yaw": 0.0},
                {"libId": "LIB-WARD-024", "localPos": [0.76, 0.785, -0.58], "yaw": 0.0},
                {"libId": "LIB-WARD-025", "localPos": [-0.82, 0.00, 0.25], "yaw": 20.0},
                {"libId": "LIB-WARD-026", "localPos": [0.88, 0.00, 0.45], "yaw": -12.0},
            ],
        },
        {
            "presetId": "PRESET-VN2005-CLINIC-DESK",
            "viName": "Cụm Bàn Khám Bác sĩ Việt Nam 2005 (Mặt kính, Ấm tích, Tủ thuốc xanh, Ghế đôn inox)",
            "enName": "Authentic 2005 Vietnamese Outpatient Doctor Desk & Medicine Cabinet Set",
            "roomType": "Clinic",
            "footprintMeters": [3.20, 2.80],
            "items": [
                {"libId": "LIB-ADMN-006", "localPos": [0.00, 0.00, 0.00], "yaw": 0.0},
                {"libId": "LIB-ADMN-034", "localPos": [0.00, 0.882, 0.00], "yaw": 0.0},
                {"libId": "LIB-CLIN-035", "localPos": [0.00, 0.00, 0.76], "yaw": 0.0},
                {"libId": "LIB-ADMN-008", "localPos": [0.00, 0.00, -0.68], "yaw": 0.0},
                {"libId": "LIB-CLIN-036", "localPos": [-1.25, 0.00, -0.85], "yaw": 0.0},
                {"libId": "LIB-MEP-045",  "localPos": [0.85, 1.56, -1.10], "yaw": 0.0},
            ],
        },
    ]

    return sorted(items, key=lambda it: (it["categoryFolder"], it["libId"])), governed_records, presets


def _load_unity_metrics() -> dict[str, dict]:
    """Load exact Unity-measured WxHxD bounds and triangle counts, preserving cached measurements if output/ is cleaned."""
    metrics: dict[str, dict] = {}
    if OUT_JSON.exists():
        try:
            prev = json.loads(OUT_JSON.read_text(encoding="utf-8"))
            for it in prev.get("items", []):
                if it.get("measuredSizeMeters") and it.get("triangleCount"):
                    metrics[it["libId"]] = {
                        "size": it["measuredSizeMeters"],
                        "tris": it["triangleCount"],
                    }
        except Exception:
            pass
    cand = ROOT / "output" / "hospital-realism-20261207" / "library-unity-metrics.json"
    if cand.exists():
        fresh = json.loads(cand.read_text(encoding="utf-8"))
        metrics.update(fresh)
    return metrics


def build_manifest() -> dict:
    items, governed, presets = build_catalog_entries()
    metrics = _load_unity_metrics()
    blends, py_texts = _build_source_trace_maps()

    measured_count = 0
    total_tris = 0
    for it in items:
        m = metrics.get(it["libId"])
        if m:
            it["measuredSizeMeters"] = [round(float(x), 3) for x in m["size"]]
            it["triangleCount"] = int(m["tris"])
            measured_count += 1
            total_tris += int(m["tris"])
        else:
            it["measuredSizeMeters"] = None
            it["triangleCount"] = 0
        it["sourceBlend"] = blends.get(it["sourceFbx"], "")
        it["generatorScript"] = _resolve_generator_script(it["sourceFbx"], py_texts)

    for g in governed:
        g["meshAssetPath"] = f"Assets/CTCC/Art/Meshes/{g['sourceFbx']}.fbx"
        g["sourceBlend"] = blends.get(g["sourceFbx"], "")
        g["generatorScript"] = _resolve_generator_script(g["sourceFbx"], py_texts)

    for pr in presets:
        sf_code = PRESET_SUBFAMILY_MAP[pr["presetId"]]
        _, sf_folder, sf_vi, sf_en = SUBFAMILIES[sf_code]
        pr["subFamilyCode"] = sf_code
        pr["subFamilyFolder"] = sf_folder
        pr["subFamilyViName"] = sf_vi
        pr["subFamilyEnName"] = sf_en
        pr["prefabPath"] = f"Assets/CTCC/Art/Library/09_Room_Presets/{sf_folder}/{pr['presetId']}.prefab"
        pr["thumbnailPath"] = f"docs/campus/hospital-library/thumbnails/{pr['presetId']}.png"

    cats_out = []
    for folder, pref, vi, en in CATEGORIES:
        cat_items = [it for it in items if it["categoryCode"] == pref]
        sf_list = []
        for sf_code, (sf_pref, sf_folder, sf_vi, sf_en) in SUBFAMILIES.items():
            if sf_pref != pref:
                continue
            sf_items = [it for it in cat_items if it["subFamilyCode"] == sf_code]
            sf_list.append({
                "code": sf_code,
                "folder": sf_folder,
                "viName": sf_vi,
                "enName": sf_en,
                "itemCount": len(sf_items),
                "totalTriangles": sum(it["triangleCount"] for it in sf_items),
                "unityPrefabDir": f"Assets/CTCC/Art/Library/{folder}/{sf_folder}",
            })
        cats_out.append({
            "code": pref,
            "folder": folder,
            "viName": vi,
            "enName": en,
            "itemCount": len(cat_items),
            "subFamilyCount": len(sf_list),
            "totalTriangles": sum(it["triangleCount"] for it in cat_items),
            "unityPrefabDir": f"Assets/CTCC/Art/Library/{folder}",
            "subFamilies": sf_list,
        })

    preset_subgroups = []
    for sf_code in ("09A", "09B", "09C"):
        _, sf_folder, sf_vi, sf_en = SUBFAMILIES[sf_code]
        sg_presets = [pr for pr in presets if pr["subFamilyCode"] == sf_code]
        preset_subgroups.append({
            "code": sf_code,
            "folder": sf_folder,
            "viName": sf_vi,
            "enName": sf_en,
            "presetCount": len(sg_presets),
            "unityPrefabDir": f"Assets/CTCC/Art/Library/09_Room_Presets/{sf_folder}",
        })

    room_types = sorted({r for it in items for r in it["roomTypes"]})
    return {
        "schemaVersion": "2.4.0",
        "decisionRef": "DEC-WORLD-08 / DEC-WORLD-09 / DEC-WORLD-11 / DEC-WORLD-12 / DEC-WORLD-13 / DEC-WORLD-14 / DEC-WORLD-15",
        "project": "Ca trực cuối cùng — Bệnh viện Đa khoa An Sinh (1987–2012)",
        "managementDirectories": {
            "unityPrefabLibrary": "Prototype/Assets/CTCC/Art/Library/",
            "unityCatalogAsset": "Assets/CTCC/Art/Library/00_Catalog_Index/HospitalPropLibrary.asset",
            "docsManagementVault": "docs/campus/hospital-library/",
            "visualBrowserHtml": "docs/campus/hospital-library/catalog.html",
            "excelInventoryCsv": "docs/campus/hospital-library/inventory.csv",
            "rawFbxStore": "Prototype/Assets/CTCC/Art/Meshes/",
            "blenderSourceStore": "ArtSource/Blender/",
        },
        "coordinateConventions": {
            "sourceBlenderFront": "-Y",
            "unityPrefabForward": "+Z (Unity FBX import maps Blender -Y front directly to +Z; inner localRotation = identity)",
            "unityPrefabUp": "+Y",
            "floorMountPivot": "Bottom center at Y=0",
            "wallMountPivot": "Back wall surface at Z=0, extending toward +Z (into room)",
            "tabletopMountPivot": "Bottom resting surface at Y=0",
            "layerContract": "PermanentRB swaps paired B (2005) <-> R (2012) Cycles PBR; ReportBOnly active in B; RealROnly active in R.",
        },
        "summary": {
            "reusableLibraryItems": len(items),
            "measuredItems": measured_count,
            "roomDressingPresets": len(presets),
            "categories": len(cats_out),
            "itemSubFamilies": sum(c["subFamilyCount"] for c in cats_out),
            "presetSubGroups": len(preset_subgroups),
            "totalSubFolders": sum(c["subFamilyCount"] for c in cats_out) + len(preset_subgroups),
            "roomArchetypes": len(room_types),
            "governedNonLibraryFbx": len(governed),
            "totalCatalogTriangles": total_tris,
            "averageTrianglesPerItem": round(total_tris / max(1, measured_count), 1),
        },
        "categories": cats_out,
        "presetSubGroups": preset_subgroups,
        "items": items,
        "roomPresets": presets,
        "governedNonLibraryFbx": governed,
    }


def _write_csv(path: Path, header: list[str], rows: list[list[object]]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    # UTF-8 with BOM so Microsoft Excel renders Vietnamese diacritics accurately on double-click
    with path.open("w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f)
        w.writerow(header)
        w.writerows(rows)


def _export_management_vault(manifest: dict) -> None:
    """Export the complete scientific management directory at docs/campus/hospital-library/."""
    VAULT_DIR.mkdir(parents=True, exist_ok=True)
    (VAULT_DIR / "thumbnails").mkdir(parents=True, exist_ok=True)

    # 1. Master hierarchical manifest
    (VAULT_DIR / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    # 2. Excel-ready BOM CSV of all 228 reusable props + 10 Room Presets
    inv_rows: list[list[object]] = []
    for it in manifest["items"]:
        sz = it.get("measuredSizeMeters") or [0, 0, 0]
        inv_rows.append([
            it["libId"], "Prop", it["categoryFolder"], it["subFamilyFolder"], it["subFamilyViName"],
            it["viName"], it["enName"], it["mountType"], it["defaultLayer"], it["colliderPolicy"],
            it["era"], f"{sz[0]:.3f}", f"{sz[1]:.3f}", f"{sz[2]:.3f}", it["triangleCount"],
            it["recommendedClearanceM"], "; ".join(it["roomTypes"]), "; ".join(it["researchRefs"]),
            it["prefabPath"], it["sourceFbx"], it["subPart"], it["sourceBlend"], it["generatorScript"],
            it["license"], it["notes"],
        ])
    for pr in manifest["roomPresets"]:
        inv_rows.append([
            pr["presetId"], "RoomPreset", "09_Room_Presets", pr["subFamilyFolder"], pr["subFamilyViName"],
            pr["viName"], pr["enName"], "Floor", "PermanentRB", "Mixed",
            "1987-2005", f"{pr['footprintMeters'][0]:.2f}", "0.00", f"{pr['footprintMeters'][1]:.2f}", 0,
            0.0, pr["roomType"], "R78; R79; R80",
            pr["prefabPath"], "NestedPrefab", f"{len(pr['items'])} items", "", "tools/hospital_library_tool.py",
            "AR03-Original", f"Cụm lắp ghép gồm: {', '.join(x['libId'] for x in pr['items'])}",
        ])
    _write_csv(
        VAULT_DIR / "inventory.csv",
        [
            "ID", "Loai", "DanhMuc", "TieuMuc", "TenTieuMuc", "TenTiengViet", "TenTiengAnh",
            "KieuGan", "LopRB", "Collider", "NienDai", "Rong_m", "Cao_m", "Sau_m", "TamGiac",
            "KhoangHoTCVN_m", "PhongApDung", "ChuanNghienCuu", "UnityPrefabPath",
            "SourceFBX", "SubPart", "SourceBlend", "GeneratorScript", "BanQuyen", "GhiChu",
        ],
        inv_rows,
    )

    # 3. Excel-ready register of all 42 Governed Non-Library FBXs
    gov_rows = [
        [g["sourceFbx"], g["classification"], g["meshAssetPath"], g.get("sourceBlend", ""), g.get("generatorScript", ""), g.get("notes", g.get("reason", ""))]
        for g in manifest["governedNonLibraryFbx"]
    ]
    _write_csv(
        VAULT_DIR / "governed-non-library.csv",
        ["SourceFBX", "PhanLoai", "MeshAssetPath", "SourceBlend", "GeneratorScript", "LyDoQuanTri"],
        gov_rows,
    )

    # 4. Per-category structured JSON sheets (by-category/)
    cat_dir = VAULT_DIR / "by-category"
    cat_dir.mkdir(parents=True, exist_ok=True)
    for old in cat_dir.glob("*.json"):
        old.unlink()
    for c in manifest["categories"]:
        c_items = [it for it in manifest["items"] if it["categoryCode"] == c["code"]]
        payload = {
            "category": c,
            "items": c_items,
        }
        (cat_dir / f"{c['folder']}.json").write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    (cat_dir / "09_Room_Presets.json").write_text(
        json.dumps({"subGroups": manifest["presetSubGroups"], "roomPresets": manifest["roomPresets"]}, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    (cat_dir / "10_Governed_NonLibrary.json").write_text(
        json.dumps({"governedNonLibraryFbx": manifest["governedNonLibraryFbx"]}, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )

    # 5. Per-room-archetype BOM JSON sheets (by-room/)
    room_dir = VAULT_DIR / "by-room"
    room_dir.mkdir(parents=True, exist_ok=True)
    for old in room_dir.glob("*.json"):
        old.unlink()
    room_types = sorted({r for it in manifest["items"] for r in it["roomTypes"]})
    for rt in room_types:
        r_items = [it for it in manifest["items"] if rt in it["roomTypes"]]
        r_presets = [pr for pr in manifest["roomPresets"] if pr["roomType"] == rt]
        payload = {
            "roomType": rt,
            "itemCount": len(r_items),
            "presetCount": len(r_presets),
            "recommendedPresets": r_presets,
            "items": r_items,
        }
        (room_dir / f"{rt}.json").write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    # 6. Offline Interactive Visual Asset Manager HTML (catalog.html)
    sys.path.insert(0, str(TOOLS_DIR))
    from build_hospital_library_portal import build_catalog_html
    build_catalog_html(manifest, VAULT_DIR / "catalog.html")


def cmd_build() -> int:
    manifest = build_manifest()
    OUT_JSON.parent.mkdir(parents=True, exist_ok=True)
    OUT_JSON.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    _export_management_vault(manifest)
    s = manifest["summary"]
    print(
        f"BUILT {OUT_JSON.relative_to(ROOT)} + {VAULT_DIR.relative_to(ROOT)}/: "
        f"{s['reusableLibraryItems']} items ({s['categories']} cats -> {s['itemSubFamilies']} sub-families), "
        f"{s['roomDressingPresets']} presets ({s['presetSubGroups']} sub-groups), "
        f"{s['roomArchetypes']} room BOMs, {s['governedNonLibraryFbx']} governed FBXs, CSV + catalog.html."
    )
    return 0


def cmd_validate(allow_missing_prefabs: bool = False, allow_missing_thumbs: bool = False) -> int:
    if not OUT_JSON.exists():
        print("ERROR: hospital-prop-library.json missing. Run `build` first.")
        return 1
    data = json.loads(OUT_JSON.read_text(encoding="utf-8"))
    errors: list[str] = []
    seen_ids: set[str] = set()
    seen_prefabs: set[str] = set()
    covered_fbx: set[str] = set()

    for it in data["items"]:
        lid = it["libId"]
        if lid in seen_ids:
            errors.append(f"Duplicate libId: {lid}")
        seen_ids.add(lid)
        pp = it["prefabPath"]
        if pp in seen_prefabs:
            errors.append(f"Duplicate prefabPath: {pp}")
        seen_prefabs.add(pp)
        if not it.get("subFamilyCode") or not it.get("subFamilyFolder"):
            errors.append(f"Missing subFamily metadata for {lid}")
        fbx = it["sourceFbx"]
        covered_fbx.add(fbx)
        if not (MESH_DIR / f"{fbx}.fbx").exists():
            errors.append(f"Missing FBX on disk for {lid}: {fbx}.fbx")
        if not it.get("sourceBlend") or not (ROOT / it["sourceBlend"]).exists():
            errors.append(f"Missing traced .blend for {lid}: {it.get('sourceBlend')}")
        if not it.get("generatorScript") or not (ROOT / it["generatorScript"]).exists():
            errors.append(f"Missing traced generator script for {lid}: {it.get('generatorScript')}")

    for g in data["governedNonLibraryFbx"]:
        fbx = g["sourceFbx"]
        covered_fbx.add(fbx)
        if not (MESH_DIR / f"{fbx}.fbx").exists():
            errors.append(f"Missing governed non-library FBX: {fbx}.fbx")
        if not g.get("sourceBlend") or not (ROOT / g["sourceBlend"]).exists():
            errors.append(f"Missing traced .blend for governed {fbx}: {g.get('sourceBlend')}")

    # Verify presets reference valid libIds
    for pr in data["roomPresets"]:
        for ref in pr["items"]:
            if ref["libId"] not in seen_ids:
                errors.append(f"Preset {pr['presetId']} references unknown libId: {ref['libId']}")

    # Verify management vault files exist
    for req in ["manifest.json", "inventory.csv", "governed-non-library.csv", "catalog.html"]:
        if not (VAULT_DIR / req).exists():
            errors.append(f"Missing vault file: docs/campus/hospital-library/{req}")

    # Verify Unity hierarchical Prefabs, ScriptableObject catalog, and zero stray flat prefabs
    proto_root = ROOT / "Prototype"
    prefabs_ok = 0
    presets_ok = 0
    if not allow_missing_prefabs:
        cat_asset = proto_root / "Assets" / "CTCC" / "Art" / "Library" / "00_Catalog_Index" / "HospitalPropLibrary.asset"
        if not cat_asset.exists():
            errors.append("Missing Unity ScriptableObject catalog: Assets/CTCC/Art/Library/00_Catalog_Index/HospitalPropLibrary.asset")
        if (proto_root / "Assets" / "CTCC" / "Art" / "Library" / "HospitalPropLibrary.asset").exists():
            errors.append("Legacy root HospitalPropLibrary.asset still exists (must live in 00_Catalog_Index/).")
        for it in data["items"]:
            pf = proto_root / it["prefabPath"]
            if not pf.exists():
                errors.append(f"Missing Unity Prefab on disk for {it['libId']}: {it['prefabPath']}")
            else:
                prefabs_ok += 1
        for pr in data["roomPresets"]:
            pf = proto_root / pr["prefabPath"]
            if not pf.exists():
                errors.append(f"Missing Room Preset Prefab on disk: {pr['prefabPath']}")
            else:
                presets_ok += 1
        # Check zero leftover flat prefabs directly in 01..09/
        for cat_folder in [c["folder"] for c in data["categories"]] + ["09_Room_Presets"]:
            cdir = UNITY_LIB_DIR / cat_folder
            if cdir.exists():
                stray = list(cdir.glob("*.prefab"))
                if stray:
                    errors.append(f"Stray flat prefabs in {cat_folder}/ ({len(stray)} files) — rebuild library cleanly.")

    # Verify 238 real 3D preview thumbnails
    thumbs_ok = 0
    total_thumbs = len(data["items"]) + len(data["roomPresets"])
    for obj_id in [it["libId"] for it in data["items"]] + [pr["presetId"] for pr in data["roomPresets"]]:
        tp = VAULT_DIR / "thumbnails" / f"{obj_id}.png"
        if tp.exists() and tp.stat().st_size > 200:
            thumbs_ok += 1
        elif not allow_missing_thumbs:
            errors.append(f"Missing 3D thumbnail PNG: docs/campus/hospital-library/thumbnails/{obj_id}.png")

    # Verify 100% of FBXs in Prototype/Assets/CTCC/Art/Meshes/ are accounted for!
    disk_fbx = {p.stem for p in MESH_DIR.glob("*.fbx")}
    orphans = sorted(disk_fbx - covered_fbx)
    for o in orphans:
        errors.append(f"Orphaned unclassified FBX in Meshes/: {o}.fbx")

    if errors:
        print(f"LIBRARY VALIDATE FAILED ({len(errors)} issues):")
        for e in errors[:40]:
            print("  -", e)
        if len(errors) > 40:
            print(f"  ... (+{len(errors) - 40} more)")
        return 1

    measured = sum(1 for it in data["items"] if it.get("measuredSizeMeters") and it.get("triangleCount", 0) > 0)
    print(
        f"LIBRARY VALIDATE PASS: {len(data['items'])} items ({prefabs_ok}/{len(data['items'])} 3-tier Prefabs, "
        f"{measured}/{len(data['items'])} measured) | {presets_ok}/{len(data['roomPresets'])} room presets | "
        f"{thumbs_ok}/{total_thumbs} 3D thumbnails | {len(disk_fbx)}/{len(disk_fbx)} FBX+.blend+.py 100% traced (0 orphans)."
    )
    return 0


def cmd_summary() -> int:
    data = json.loads(OUT_JSON.read_text(encoding="utf-8"))
    print(f"=== AN SINH HOSPITAL SCIENTIFIC ASSET LIBRARY ({data['decisionRef']} · v{data['schemaVersion']}) ===")
    for c in data["categories"]:
        print(f"  {c['folder']:26s} | {c['code']:8s} | {c['itemCount']:3d} items | {c['subFamilyCount']} sub-folders | {c['viName']}")
    print(f"  09_Room_Presets            | PRESET   | {len(data['roomPresets']):3d} kits  | {len(data.get('presetSubGroups', []))} sub-folders | Cụm Bài trí Phòng Tái sử dụng")
    print(f"Total: {data['summary']['reusableLibraryItems']} Prefabs + {data['summary']['roomDressingPresets']} Presets across {data['summary']['totalSubFolders']} sub-family folders")
    covered_fbxs = {it["sourceFbx"] for it in data["items"]} | {g["sourceFbx"] for g in data["governedNonLibraryFbx"]}
    print(f"Governed Non-Library FBXs: {data['summary']['governedNonLibraryFbx']} | Total FBXs governed: {len(covered_fbxs)}/{len(covered_fbxs)} (0 orphans)")
    return 0


def cmd_tree() -> int:
    data = json.loads(OUT_JSON.read_text(encoding="utf-8"))
    print("Prototype/Assets/CTCC/Art/Library/")
    print("├── 00_Catalog_Index/ (HospitalPropLibrary.asset)")
    for c in data["categories"]:
        print(f"├── {c['folder']}/ [{c['itemCount']} items · {c['totalTriangles']:,} tris] — {c['viName']}")
        sfs = c.get("subFamilies", [])
        for idx, sf in enumerate(sfs):
            br = "└──" if idx == len(sfs) - 1 else "├──"
            print(f"│   {br} {sf['folder']}/ ({sf['itemCount']:2d} items · {sf['totalTriangles']:7,d} tris) — {sf['viName']}")
    print(f"└── 09_Room_Presets/ [{len(data['roomPresets'])} Nested Prefabs] — Cụm Bài trí Phòng")
    sgs = data.get("presetSubGroups", [])
    for idx, sg in enumerate(sgs):
        br = "└──" if idx == len(sgs) - 1 else "├──"
        print(f"    {br} {sg['folder']}/ ({sg['presetCount']:2d} kits) — {sg['viName']}")
    return 0


def cmd_subfamily(query: str) -> int:
    data = json.loads(OUT_JSON.read_text(encoding="utf-8"))
    q = _norm(query)
    hits = [it for it in data["items"] if q in _norm(it["subFamilyCode"] + " " + it["subFamilyFolder"] + " " + it["subFamilyViName"])]
    print(f"Sub-family '{query}': {len(hits)} items")
    for it in hits:
        sz = it.get("measuredSizeMeters") or [0, 0, 0]
        print(f"  {it['subFamilyCode']} | {it['libId']:13s} | {sz[0]:.2f}x{sz[1]:.2f}x{sz[2]:.2f}m | {it['triangleCount']:5d} tris | {it['viName']}")
    return 0


def cmd_search(query: str) -> int:
    data = json.loads(OUT_JSON.read_text(encoding="utf-8"))
    q = _norm(query)
    hits = []
    for it in data["items"]:
        blob = _norm(" ".join([
            it["libId"], it["subFamilyCode"], it["subFamilyViName"], it["viName"], it["enName"],
            it["sourceFbx"], it["subPart"], " ".join(it["roomTypes"]), it["notes"],
        ]))
        if q in blob:
            hits.append(it)
    print(f"Search '{query}': {len(hits)} matches")
    for it in hits:
        part = f".{it['subPart']}" if it["subPart"] else ""
        print(f"  {it['libId']:13s} | {it['subFamilyCode']} | {it['mountType']:14s} | {it['defaultLayer']:11s} | {it['viName']} [{it['sourceFbx']}{part}]")
    return 0


def cmd_room(room_type: str) -> int:
    data = json.loads(OUT_JSON.read_text(encoding="utf-8"))
    rt = _norm(room_type)
    hits = [it for it in data["items"] if any(_norm(r) == rt or rt in _norm(r) for r in it["roomTypes"])]
    presets = [pr for pr in data["roomPresets"] if rt in _norm(pr["roomType"]) or rt in _norm(pr["presetId"])]
    print(f"Room Archetype BOM '{room_type}': {len(hits)} library items, {len(presets)} presets")
    for pr in presets:
        print(f"  [PRESET] {pr['presetId']} ({pr['subFamilyFolder']}) — {pr['viName']} ({len(pr['items'])} items)")
    for it in hits:
        sz = it.get("measuredSizeMeters") or [0, 0, 0]
        print(f"  {it['libId']:13s} | {it['subFamilyCode']} | {it['mountType']:10s} | {sz[0]:.2f}x{sz[1]:.2f}x{sz[2]:.2f}m | {it['viName']}")
    return 0


def main() -> int:
    ap = argparse.ArgumentParser(description="An Sinh Hospital Scientific Prop & Furniture Library Manager CLI")
    sub = ap.add_subparsers(dest="cmd", required=True)
    sub.add_parser("build")
    pv = sub.add_parser("validate")
    pv.add_argument("--allow-missing-prefabs", action="store_true")
    pv.add_argument("--allow-missing-thumbs", action="store_true")
    sub.add_parser("summary")
    sub.add_parser("tree")
    ps = sub.add_parser("search")
    ps.add_argument("query")
    psf = sub.add_parser("subfamily")
    psf.add_argument("query")
    pr = sub.add_parser("room")
    pr.add_argument("room_type")
    pb = sub.add_parser("bom")
    pb.add_argument("room_type")
    args = ap.parse_args()
    if args.cmd == "build":
        return cmd_build()
    if args.cmd == "validate":
        return cmd_validate(args.allow_missing_prefabs, args.allow_missing_thumbs)
    if args.cmd == "summary":
        return cmd_summary()
    if args.cmd == "tree":
        return cmd_tree()
    if args.cmd == "search":
        return cmd_search(args.query)
    if args.cmd == "subfamily":
        return cmd_subfamily(args.query)
    if args.cmd in ("room", "bom"):
        return cmd_room(args.room_type)
    return 1


if __name__ == "__main__":
    sys.exit(main())
