import { cleanPersianText, normalizeDigits } from 'src/utils/sharedValidators';

export interface ConstantLookupLike {
  readonly id: string;
  readonly title: string;
  readonly constantValue?: string | null;
}

import { Capacitor } from '@capacitor/core';

export interface AhvazNeighborhood {
  readonly id: string;
  readonly constantId: string;
  readonly constantValue: string;
  readonly name: string;
  readonly aliases: readonly string[];
  readonly region: string;
  readonly regionConstantId: string;
  readonly center: [number, number]; // [lat, lng]
  readonly polygon: [number, number][]; // [[lat, lng], ...] closed ring
  readonly description: string;
}

export interface HeatStyleResult {
  readonly ratio: number;
  readonly color: string;
  readonly borderColor: string;
  readonly fillOpacity: number;
  readonly label: string;
}

export interface RegionalColorStyle {
  readonly fillColor: string;
  readonly strokeColor: string;
  readonly fillOpacity: number;
  readonly label: string;
}

export const NEIGHBORHOODS_ROOT_ID = '92d12dd3-909a-4fec-8ef1-1eecf159ea34';
export const REGIONS_ROOT_ID = '36f720a6-c541-4bff-ba37-65ae7f5e7a08';

export const AHVAZ_CENTER: [number, number] = [31.3183, 48.6706];
export const AHVAZ_DEFAULT_ZOOM = 12;

export const AHVAZ_BOUNDS: [[number, number], [number, number]] = [
  [31.242, 48.555],
  [31.42, 48.805],
];

export const UNIT_MARKER_COLOR = '#16a34a';
export const INSPECTOR_MARKER_COLOR = '#7c3aed';
export const REGIONAL_COLORS = {
  unassigned: '#2563eb',
  assigned: '#16a34a',
} as const;

const REGION_CONSTANT_IDS = {
  REG_1: 'ef9913c5-64bc-484e-ad00-48984d4dd923',
  REG_2: '56571956-f018-499a-9790-84080a4d11cf',
  REG_3: '4fcb03f9-e3e7-4493-93ce-e06f1be407e4',
  REG_4: '090ba18d-8355-4e7b-a63a-d21afc78d771',
  REG_5: '9a4424a0-eaf0-401b-9347-9b58cf57c808',
  REG_6: '4992874f-4d10-4507-b99c-0d0b4515d7a0',
  REG_7: '3f41d096-37b1-42d7-acf3-fbcd79b73ebc',
  REG_8: 'ec8fc954-7dc2-4ab1-8df1-2b82eccbfb83',
} as const;

/**
 * Exact 40 neighborhoods registered in SQL tblConstant under ParentId = NEIGHBORHOODS.
 */
export const ahvazNeighborhoods: AhvazNeighborhood[] = [
  // --- منطقه ۲ ---
  {
    id: 'kianpars',
    constantId: 'e477f9da-49d7-4bad-b806-065d065bb83c',
    constantValue: 'NEIGH_KIANPARS',
    name: 'کیانپارس',
    aliases: ['کیان پارس'],
    region: 'منطقه ۲',
    regionConstantId: REGION_CONSTANT_IDS.REG_2,
    center: [31.34437, 48.6866],
    polygon: [
      [31.3305, 48.6738],
      [31.3323, 48.675],
      [31.3355, 48.6853],
      [31.3398, 48.6912],
      [31.3442, 48.6961],
      [31.348, 48.6975],
      [31.3556, 48.6996],
      [31.3585, 48.699],
      [31.358, 48.689],
      [31.3575, 48.6825],
      [31.3508, 48.6796],
      [31.3445, 48.6771],
      [31.3397, 48.6752],
      [31.336, 48.6735],
      [31.333, 48.6715],
      [31.3305, 48.6738],
    ],
    description: 'شمال غربی کارون، محور تجاری خیابان وهابی و چمران',
  },
  {
    id: 'kianabad',
    constantId: '5bbf0a0c-9947-48f6-b02a-dcc71cc6cd39',
    constantValue: 'NEIGH_KIANABAD',
    name: 'کیان‌آباد',
    aliases: ['کیان آباد', 'کیاناباد'],
    region: 'منطقه ۲',
    regionConstantId: REGION_CONSTANT_IDS.REG_2,
    center: [31.352, 48.674],
    polygon: [
      [31.333, 48.6715],
      [31.336, 48.6735],
      [31.3397, 48.6752],
      [31.3445, 48.6771],
      [31.3508, 48.6796],
      [31.3575, 48.6825],
      [31.362, 48.678],
      [31.365, 48.672],
      [31.358, 48.6705],
      [31.351, 48.6685],
      [31.345, 48.666],
      [31.337, 48.664],
      [31.333, 48.6715],
    ],
    description: 'محدوده غربی کیانپارس، خیابان‌های زوج و فرد و وهابی',
  },
  {
    id: 'seyed_khalaf',
    constantId: '4fb16c86-c420-47b3-b1dc-99de4253120f',
    constantValue: 'NEIGH_SEYED_KHALAF',
    name: 'سیدخلف',
    aliases: ['سید خلف'],
    region: 'منطقه ۲',
    regionConstantId: REGION_CONSTANT_IDS.REG_2,
    center: [31.368, 48.691],
    polygon: [
      [31.3585, 48.699],
      [31.358, 48.689],
      [31.3575, 48.6825],
      [31.365, 48.685],
      [31.371, 48.687],
      [31.374, 48.688],
      [31.3745, 48.693],
      [31.372, 48.698],
      [31.366, 48.6985],
      [31.3585, 48.699],
    ],
    description: 'شمال کیانپارس، امتداد ساحلی کارون و نمایشگاه بین‌المللی خوزستان',
  },
  {
    id: 'mehrshahr',
    constantId: '6d827e27-9d25-4031-a1ef-147d7d8dab70',
    constantValue: 'NEIGH_MEHRSHAHR',
    name: 'مهرشهر',
    aliases: ['مهر شهر'],
    region: 'منطقه ۲',
    regionConstantId: REGION_CONSTANT_IDS.REG_2,
    center: [31.355, 48.651],
    polygon: [
      [31.337, 48.664],
      [31.345, 48.666],
      [31.351, 48.6685],
      [31.358, 48.6705],
      [31.365, 48.672],
      [31.3645, 48.664],
      [31.364, 48.658],
      [31.362, 48.648],
      [31.357, 48.645],
      [31.353, 48.644],
      [31.345, 48.642],
      [31.34, 48.653],
      [31.337, 48.664],
    ],
    description: 'غرب کیان‌آباد، فازهای مسکونی و تجاری نوساز مهرشهر',
  },
  {
    id: 'kianshahr',
    constantId: '55c27e67-1b5a-4bde-a125-e1e014175598',
    constantValue: 'NEIGH_KIANSHAHR',
    name: 'کیانشهر',
    aliases: ['کیان شهر'],
    region: 'منطقه ۲',
    regionConstantId: REGION_CONSTANT_IDS.REG_2,
    center: [31.378, 48.658],
    polygon: [
      [31.365, 48.672],
      [31.3645, 48.664],
      [31.364, 48.658],
      [31.362, 48.648],
      [31.369, 48.6465],
      [31.375, 48.646],
      [31.385, 48.648],
      [31.39, 48.658],
      [31.388, 48.668],
      [31.382, 48.6695],
      [31.375, 48.6705],
      [31.365, 48.672],
    ],
    description: 'شمال غربی اهواز، بلوار امام رضا، ورودی جاده اندیمشک',
  },
  {
    id: 'amaniyeh',
    constantId: '3913742d-3184-4868-9029-362c5297d667',
    constantValue: 'NEIGH_AMANIEH',
    name: 'امانیه',
    aliases: ['کوی امانیه'],
    region: 'منطقه ۲',
    regionConstantId: REGION_CONSTANT_IDS.REG_2,
    center: [31.32493, 48.66845],
    polygon: [
      [31.3305, 48.6738],
      [31.328, 48.674],
      [31.3255, 48.6742],
      [31.3225, 48.6725],
      [31.3195, 48.6698],
      [31.3185, 48.668],
      [31.3175, 48.666],
      [31.319, 48.662],
      [31.321, 48.658],
      [31.3245, 48.66],
      [31.328, 48.6625],
      [31.33, 48.6655],
      [31.332, 48.6685],
      [31.3305, 48.6738],
    ],
    description: 'مرکز اداری اهواز، میدان ساعت، راه‌آهن و ادارات دولتی',
  },

  // --- منطقه ۱ ---
  {
    id: 'naderi',
    constantId: '5ee653d8-fb14-4f42-800a-9b47a372905a',
    constantValue: 'NEIGH_NADRI_CENTER',
    name: 'نادری و مرکز شهر',
    aliases: ['نادری', 'مرکز شهر', 'سلمان فارسی', 'بازار نادری'],
    region: 'منطقه ۱',
    regionConstantId: REGION_CONSTANT_IDS.REG_1,
    center: [31.31579, 48.68033],
    polygon: [
      [31.3252, 48.6748],
      [31.3225, 48.6728],
      [31.3195, 48.6705],
      [31.316, 48.6725],
      [31.3145, 48.678],
      [31.313, 48.682],
      [31.31, 48.687],
      [31.3135, 48.6875],
      [31.319, 48.688],
      [31.3245, 48.6885],
      [31.325, 48.681],
      [31.3252, 48.6748],
    ],
    description: 'قلب تجاری اهواز، خیابان سلمان فارسی و امام خمینی',
  },
  {
    id: 'bagh_moein',
    constantId: '98f41829-7eec-4e58-9941-5970faa39c41',
    constantValue: 'NEIGH_BAGH_MOEIN',
    name: 'باغ معین و ۲۴ متری',
    aliases: ['باغ معین', '۲۴ متری', 'آزادگان'],
    region: 'منطقه ۱',
    regionConstantId: REGION_CONSTANT_IDS.REG_1,
    center: [31.327, 48.6885],
    polygon: [
      [31.3252, 48.6748],
      [31.325, 48.681],
      [31.3245, 48.6885],
      [31.328, 48.6915],
      [31.332, 48.694],
      [31.333, 48.688],
      [31.3315, 48.682],
      [31.332, 48.678],
      [31.3285, 48.6755],
      [31.3252, 48.6748],
    ],
    description: 'خیابان آزادگان (۲۴ متری)، ساحلی شرقی کارون، بیمارستان امام و هتل پارس',
  },
  {
    id: 'padadshahr',
    constantId: '0b66cfd5-9f8e-4081-8fb1-91fd71f6b4ca',
    constantValue: 'NEIGH_PADADSHAHR',
    name: 'پادادشهر',
    aliases: ['پاداد'],
    region: 'منطقه ۱',
    regionConstantId: REGION_CONSTANT_IDS.REG_1,
    center: [31.30501, 48.69061],
    polygon: [
      [31.316, 48.6725],
      [31.3145, 48.678],
      [31.313, 48.682],
      [31.31, 48.687],
      [31.3075, 48.6905],
      [31.305, 48.693],
      [31.301, 48.6945],
      [31.3005, 48.689],
      [31.3, 48.682],
      [31.298, 48.676],
      [31.2965, 48.6695],
      [31.302, 48.67],
      [31.307, 48.6705],
      [31.312, 48.6715],
      [31.316, 48.6725],
    ],
    description: 'جنوب شرقی اهواز، خیابان ۱۰ پاداد و جوادالائمه',
  },
  {
    id: 'phase1_padad',
    constantId: 'b7bbe1f9-2f4c-4d59-8b9f-9d1bdd17b577',
    constantValue: 'NEIGH_PADAD_FAZ1',
    name: 'فاز ۱ پادادشهر',
    aliases: ['فاز یک پادادشهر', 'فاز 1 پادادشهر', 'کوی استادان'],
    region: 'منطقه ۱',
    regionConstantId: REGION_CONSTANT_IDS.REG_1,
    center: [31.299, 48.686],
    polygon: [
      [31.301, 48.6945],
      [31.3005, 48.689],
      [31.3, 48.682],
      [31.298, 48.676],
      [31.2965, 48.6695],
      [31.2935, 48.6685],
      [31.291, 48.668],
      [31.2925, 48.675],
      [31.293, 48.682],
      [31.294, 48.69],
      [31.295, 48.6955],
      [31.298, 48.695],
      [31.301, 48.6945],
    ],
    description: 'بین پادادشهر و اتوبان آیت‌الله بهبهانی، کوی استادان',
  },
  {
    id: 'zibashahr',
    constantId: '709b1689-a57b-4362-8c9a-cb51ff518c71',
    constantValue: 'NEIGH_ZIBA_SHAHR',
    name: 'زیباشهر',
    aliases: ['زیبا شهر'],
    region: 'منطقه ۱',
    regionConstantId: REGION_CONSTANT_IDS.REG_1,
    center: [31.309, 48.708],
    polygon: [
      [31.31, 48.687],
      [31.3075, 48.6905],
      [31.305, 48.693],
      [31.301, 48.6945],
      [31.301, 48.705],
      [31.303, 48.716],
      [31.308, 48.719],
      [31.315, 48.718],
      [31.314, 48.711],
      [31.313, 48.705],
      [31.3115, 48.695],
      [31.31, 48.687],
    ],
    description: 'شرق پادادشهر، بلوار دستغیب و مراکز خرید محلی',
  },

  // --- منطقه ۳ ---
  {
    id: 'zeytoun',
    constantId: '9a29d1f1-cfe2-463a-8aac-078333c5a831',
    constantValue: 'NEIGH_ZEYTOON_KARMANDI',
    name: 'زیتون کارمندی',
    aliases: ['زیتون', 'کوی زیتون کارمندی'],
    region: 'منطقه ۳',
    regionConstantId: REGION_CONSTANT_IDS.REG_3,
    center: [31.35445, 48.72222],
    polygon: [
      [31.344, 48.715],
      [31.347, 48.7165],
      [31.35, 48.718],
      [31.353, 48.72],
      [31.356, 48.722],
      [31.358, 48.7245],
      [31.36, 48.727],
      [31.362, 48.731],
      [31.3585, 48.731],
      [31.355, 48.731],
      [31.351, 48.7295],
      [31.348, 48.728],
      [31.346, 48.721],
      [31.344, 48.715],
    ],
    description: 'شمال شرقی کارون، فلکه سنگر، فلکه چیتا و خیابان حجت',
  },
  {
    id: 'kouy_javaheri',
    constantId: '0a6b18e1-28a9-48c8-9aed-fae9d3d853a3',
    constantValue: 'NEIGH_KOOY_JAVAHERI',
    name: 'کوی جواهری',
    aliases: ['جواهری', 'شهرک جواهری'],
    region: 'منطقه ۳',
    regionConstantId: REGION_CONSTANT_IDS.REG_3,
    center: [31.359, 48.728],
    polygon: [
      [31.356, 48.722],
      [31.357, 48.725],
      [31.358, 48.73],
      [31.362, 48.733],
      [31.365, 48.734],
      [31.366, 48.731],
      [31.364, 48.725],
      [31.36, 48.722],
      [31.356, 48.722],
    ],
    description: 'حدفاصل زیتون کارمندی و اتوبان پاسداران، خیابان فردوس و هجرت',
  },
  {
    id: 'kourosh',
    constantId: 'e062bc6e-015d-4876-8b6c-3cca882bd1d1',
    constantValue: 'NEIGH_KOOY_MELLAT',
    name: 'کوی ملت (کوروش)',
    aliases: ['کوی ملت', 'کوروش', 'دانیال'],
    region: 'منطقه ۳',
    regionConstantId: REGION_CONSTANT_IDS.REG_3,
    center: [31.36566, 48.73722],
    polygon: [
      [31.364, 48.726],
      [31.365, 48.73],
      [31.366, 48.734],
      [31.3645, 48.74],
      [31.362, 48.746],
      [31.367, 48.75],
      [31.372, 48.752],
      [31.3745, 48.749],
      [31.376, 48.746],
      [31.378, 48.738],
      [31.375, 48.735],
      [31.372, 48.732],
      [31.368, 48.728],
      [31.364, 48.726],
    ],
    description: 'شرق اهواز، فازهای مسکونی و تجاری کوروش، خیابان دانیال',
  },
  {
    id: 'melli_rah',
    constantId: 'ab3a813e-9d82-4542-90cc-aa616fd3051e',
    constantValue: 'NEIGH_MELIRAH',
    name: 'ملی‌راه',
    aliases: ['ملی راه'],
    region: 'منطقه ۳',
    regionConstantId: REGION_CONSTANT_IDS.REG_3,
    center: [31.346, 48.728],
    polygon: [
      [31.34, 48.702],
      [31.343, 48.7035],
      [31.346, 48.705],
      [31.351, 48.7085],
      [31.355, 48.712],
      [31.356, 48.722],
      [31.353, 48.72],
      [31.35, 48.718],
      [31.347, 48.7165],
      [31.344, 48.715],
      [31.342, 48.729],
      [31.3465, 48.73],
      [31.348, 48.728],
      [31.34, 48.702],
    ],
    description: 'جنوب زیتون کارمندی، انتهای خیابان زاویه، نزدیک پارک لاله و چمران',
  },
  {
    id: 'kouy_naft',
    constantId: '561bef78-2d72-4926-a511-355537c2136b',
    constantValue: 'NEIGH_KOOY_NAFT',
    name: 'کوی نفت و شهرک نفت',
    aliases: ['کوی نفت', 'شهرک نفت', 'کانون نفت'],
    region: 'منطقه ۳',
    regionConstantId: REGION_CONSTANT_IDS.REG_3,
    center: [31.356, 48.756],
    polygon: [
      [31.348, 48.728],
      [31.351, 48.7295],
      [31.355, 48.731],
      [31.3585, 48.731],
      [31.362, 48.731],
      [31.361, 48.74],
      [31.36, 48.748],
      [31.361, 48.758],
      [31.362, 48.765],
      [31.356, 48.767],
      [31.35, 48.768],
      [31.347, 48.764],
      [31.345, 48.76],
      [31.3465, 48.744],
      [31.348, 48.728],
    ],
    description: 'شرق فرودگاه بین‌المللی اهواز، شهرک مسکونی نفت و کانون نفت',
  },
  {
    id: 'kouy_pirouzi',
    constantId: 'b9684936-9c05-4626-b2b8-920033665b8a',
    constantValue: 'NEIGH_KOOY_PIROOZI',
    name: 'کوی پیروزی و فرهنگیان',
    aliases: ['کوی پیروزی', 'پیروزی', 'فرهنگیان'],
    region: 'منطقه ۳',
    regionConstantId: REGION_CONSTANT_IDS.REG_3,
    center: [31.381, 48.739],
    polygon: [
      [31.372, 48.732],
      [31.375, 48.735],
      [31.378, 48.738],
      [31.376, 48.746],
      [31.381, 48.747],
      [31.385, 48.748],
      [31.39, 48.745],
      [31.389, 48.74],
      [31.388, 48.735],
      [31.38, 48.733],
      [31.372, 48.732],
    ],
    description: 'شمال کوی ملت، در مجاورت اتوبان پاسداران و ورودی زرگان',
  },
  {
    id: 'zargan',
    constantId: 'ab7d548a-b529-46a1-913a-f9fc3064fd55',
    constantValue: 'NEIGH_ZARGAN',
    name: 'زرگان',
    aliases: ['نیروگاه زرگان', 'کوی زرگان'],
    region: 'منطقه ۳',
    regionConstantId: REGION_CONSTANT_IDS.REG_3,
    center: [31.401, 48.755],
    polygon: [
      [31.388, 48.735],
      [31.392, 48.738],
      [31.398, 48.745],
      [31.405, 48.752],
      [31.415, 48.76],
      [31.415, 48.772],
      [31.405, 48.766],
      [31.395, 48.76],
      [31.39, 48.745],
      [31.388, 48.735],
    ],
    description: 'مدخل شمال شرقی اهواز، جاده مسجدسلیمان، نیروگاه زرگان و اصناف صنعتی',
  },

  // --- منطقه ۴ ---
  {
    id: 'lashkarabad',
    constantId: '0853f2f3-fa09-4374-b66b-0263a81fd4dd',
    constantValue: 'NEIGH_LASHKARABAD',
    name: 'لشکرآباد (رفیش)',
    aliases: ['لشکرآباد', 'لشکر آباد', 'رفیش', 'انوشه'],
    region: 'منطقه ۴',
    regionConstantId: REGION_CONSTANT_IDS.REG_4,
    center: [31.312, 48.665],
    polygon: [
      [31.3195, 48.6698],
      [31.3185, 48.668],
      [31.3175, 48.666],
      [31.315, 48.663],
      [31.313, 48.66],
      [31.3105, 48.6585],
      [31.308, 48.658],
      [31.3085, 48.661],
      [31.309, 48.663],
      [31.311, 48.665],
      [31.313, 48.667],
      [31.316, 48.6685],
      [31.3195, 48.6698],
    ],
    description: 'خیابان انوشه، میدان دانشگاه، مرکز غذای سنتی و فلافل اهواز',
  },
  {
    id: 'daneshgah',
    constantId: 'ef35fcdc-6a88-464f-82db-70baa8497871',
    constantValue: 'NEIGH_KOOY_BOOSTAN',
    name: 'کوی بوستان و دانشگاه',
    aliases: ['کوی بوستان', 'بوستان', 'دانشگاه چمران', 'کوی اساتید'],
    region: 'منطقه ۴',
    regionConstantId: REGION_CONSTANT_IDS.REG_4,
    center: [31.304, 48.655],
    polygon: [
      [31.309, 48.663],
      [31.3085, 48.661],
      [31.308, 48.658],
      [31.305, 48.653],
      [31.302, 48.652],
      [31.298, 48.651],
      [31.297, 48.656],
      [31.298, 48.66],
      [31.3005, 48.6615],
      [31.303, 48.662],
      [31.306, 48.6625],
      [31.309, 48.663],
    ],
    description: 'مجتمع دانشگاه شهید چمران و کوی اساتید بوستان',
  },
  {
    id: 'golestan',
    constantId: 'cafee206-be71-41aa-a45c-8ab4e56a3647',
    constantValue: 'NEIGH_GOLESTAN',
    name: 'گلستان',
    aliases: ['کوی گلستان', 'سعدی گلستان'],
    region: 'منطقه ۴',
    regionConstantId: REGION_CONSTANT_IDS.REG_4,
    center: [31.28966, 48.64587],
    polygon: [
      [31.302, 48.654],
      [31.298, 48.651],
      [31.293, 48.651],
      [31.288, 48.651],
      [31.283, 48.6495],
      [31.278, 48.648],
      [31.277, 48.638],
      [31.282, 48.639],
      [31.288, 48.64],
      [31.292, 48.641],
      [31.296, 48.642],
      [31.299, 48.648],
      [31.302, 48.654],
    ],
    description: 'جنوب غربی کارون، بلوار فروردین و خیابان اصلی گلستان',
  },
  {
    id: 'farhangshahr',
    constantId: 'b99583a0-e30d-46f7-be18-07f67f871497',
    constantValue: 'NEIGH_FARHANGSHAHR',
    name: 'فرهنگشهر',
    aliases: ['فرهنگ‌شهر', 'فرهنگ شهر', 'کوی فرهنگ'],
    region: 'منطقه ۴',
    regionConstantId: REGION_CONSTANT_IDS.REG_4,
    center: [31.298, 48.627],
    polygon: [
      [31.302, 48.654],
      [31.299, 48.648],
      [31.296, 48.642],
      [31.292, 48.641],
      [31.288, 48.64],
      [31.2905, 48.6355],
      [31.293, 48.631],
      [31.2955, 48.627],
      [31.298, 48.623],
      [31.3025, 48.624],
      [31.307, 48.625],
      [31.3065, 48.6305],
      [31.306, 48.636],
      [31.304, 48.645],
      [31.302, 48.654],
    ],
    description: 'بلوار فرهنگ، دانشگاه آزاد، بافت تجاری و مسکونی',
  },
  {
    id: 'shahrak_daneshgah',
    constantId: '6688d838-df60-433b-96b7-ce515fc979f7',
    constantValue: 'NEIGH_SHAHRAK_DANESHGAH',
    name: 'شهرک دانشگاه',
    aliases: ['دانشجو', 'شهرک دانشجو'],
    region: 'منطقه ۴',
    regionConstantId: REGION_CONSTANT_IDS.REG_4,
    center: [31.282, 48.628],
    polygon: [
      [31.298, 48.623],
      [31.2955, 48.627],
      [31.293, 48.631],
      [31.2875, 48.632],
      [31.282, 48.633],
      [31.2785, 48.6335],
      [31.275, 48.634],
      [31.2745, 48.629],
      [31.274, 48.624],
      [31.28, 48.623],
      [31.286, 48.622],
      [31.292, 48.6225],
      [31.298, 48.623],
    ],
    description: 'جنوب غربی دانشگاه چمران و خیابان‌های دانشجو',
  },
  {
    id: 'pardis',
    constantId: '12ff4016-7585-4022-81c3-b14aad59b0e0',
    constantValue: 'NEIGH_PARDIS',
    name: 'پردیس',
    aliases: ['شهرک پردیس', 'بلوار گلشن'],
    region: 'منطقه ۴',
    regionConstantId: REGION_CONSTANT_IDS.REG_4,
    center: [31.296, 48.611],
    polygon: [
      [31.307, 48.625],
      [31.3025, 48.624],
      [31.298, 48.623],
      [31.292, 48.6225],
      [31.286, 48.622],
      [31.28, 48.623],
      [31.274, 48.624],
      [31.276, 48.616],
      [31.278, 48.608],
      [31.2815, 48.605],
      [31.285, 48.602],
      [31.2915, 48.6015],
      [31.298, 48.601],
      [31.3015, 48.6025],
      [31.305, 48.604],
      [31.306, 48.609],
      [31.307, 48.614],
      [31.307, 48.625],
    ],
    description: 'بلوار گلشن، بازارچه‌های تجاری پردیس و اصناف خدماتی',
  },
  {
    id: 'baharestan',
    constantId: 'b28fab05-c40b-45b9-bf57-9ae1a0e9200e',
    constantValue: 'NEIGH_BAHARESTAN',
    name: 'بهارستان',
    aliases: ['شهرک بهارستان', 'شمشیرگرها'],
    region: 'منطقه ۴',
    regionConstantId: REGION_CONSTANT_IDS.REG_4,
    center: [31.275, 48.615],
    polygon: [
      [31.286, 48.622],
      [31.28, 48.623],
      [31.274, 48.624],
      [31.2745, 48.629],
      [31.275, 48.634],
      [31.2725, 48.6325],
      [31.27, 48.631],
      [31.2685, 48.623],
      [31.267, 48.615],
      [31.2725, 48.6115],
      [31.278, 48.608],
      [31.2815, 48.605],
      [31.286, 48.622],
    ],
    description: 'جنوب پردیس، شمشیرگرها، کارگاه‌های صنعتی و فنی',
  },

  // --- منطقه ۵ ---
  {
    id: 'malashieh',
    constantId: 'df73b71d-0aa0-4a73-bf93-c7031dcfd4f8',
    constantValue: 'NEIGH_MALASHIEH',
    name: 'ملاشیه',
    aliases: ['جاده خرمشهر'],
    region: 'منطقه ۵',
    regionConstantId: REGION_CONSTANT_IDS.REG_5,
    center: [31.262, 48.598],
    polygon: [
      [31.278, 48.608],
      [31.2725, 48.6115],
      [31.267, 48.615],
      [31.266, 48.62],
      [31.265, 48.625],
      [31.2585, 48.6215],
      [31.252, 48.618],
      [31.25, 48.6065],
      [31.248, 48.595],
      [31.255, 48.5915],
      [31.262, 48.588],
      [31.2685, 48.598],
      [31.275, 48.608],
      [31.278, 48.608],
    ],
    description: 'ابتدای جاده اهواز-خرمشهر، کانون اصناف فنی و تراشکاری سنگین',
  },

  // --- منطقه ۶ ---
  {
    id: 'kampelo',
    constantId: '8da6dbbd-178b-494c-bd6f-ea5d5b3d3c09',
    constantValue: 'NEIGH_KAMPELOO',
    name: 'کمپلو (کوی انقلاب)',
    aliases: ['کمپلو', 'کوی انقلاب', 'انقلاب'],
    region: 'منطقه ۶',
    regionConstantId: REGION_CONSTANT_IDS.REG_6,
    center: [31.33231, 48.64352],
    polygon: [
      [31.321, 48.658],
      [31.3245, 48.66],
      [31.328, 48.6625],
      [31.3305, 48.6635],
      [31.333, 48.664],
      [31.3345, 48.658],
      [31.336, 48.652],
      [31.337, 48.647],
      [31.338, 48.642],
      [31.334, 48.64],
      [31.33, 48.638],
      [31.328, 48.637],
      [31.326, 48.636],
      [31.325, 48.6415],
      [31.324, 48.647],
      [31.3225, 48.6525],
      [31.321, 48.658],
    ],
    description: 'غرب اهواز، میدان ۱۵ خرداد، خیابان امیرکبیر و ناصرخسرو',
  },
  {
    id: 'khashayar',
    constantId: '86af682e-9c9f-402b-8b56-8c29ab59c99d',
    constantValue: 'NEIGH_KHASHAYAR',
    name: 'خشایار',
    aliases: ['بنی هاشم', 'کوی خشایار'],
    region: 'منطقه ۶',
    regionConstantId: REGION_CONSTANT_IDS.REG_6,
    center: [31.32152, 48.64569],
    polygon: [
      [31.326, 48.636],
      [31.325, 48.6415],
      [31.324, 48.647],
      [31.3225, 48.6525],
      [31.321, 48.658],
      [31.319, 48.657],
      [31.3175, 48.656],
      [31.315, 48.655],
      [31.313, 48.654],
      [31.314, 48.648],
      [31.315, 48.642],
      [31.316, 48.6385],
      [31.317, 48.635],
      [31.3215, 48.6355],
      [31.326, 48.636],
    ],
    description: 'جنوب کوی انقلاب، بلوار بنی‌هاشم، راسته ابزارآلات و اصناف',
  },
  {
    id: 'alavi',
    constantId: '10628097-f03d-478a-8c31-affe306df598',
    constantValue: 'NEIGH_KOOY_ALAVI',
    name: 'کوی علوی (شلحه)',
    aliases: ['کوی علوی', 'علوی', 'شلحه', 'فراهانی'],
    region: 'منطقه ۶',
    regionConstantId: REGION_CONSTANT_IDS.REG_6,
    center: [31.326, 48.618],
    polygon: [
      [31.326, 48.636],
      [31.3215, 48.6355],
      [31.317, 48.635],
      [31.3165, 48.6285],
      [31.316, 48.622],
      [31.3165, 48.6155],
      [31.317, 48.609],
      [31.321, 48.6085],
      [31.325, 48.608],
      [31.329, 48.61],
      [31.333, 48.612],
      [31.332, 48.6185],
      [31.331, 48.625],
      [31.3285, 48.6305],
      [31.326, 48.636],
    ],
    description: 'غرب خشایار، بازار کیان و خیابان فراهانی، بازار سنتی صنف میوه و تره‌بار',
  },
  {
    id: 'ein2',
    constantId: '51ea751c-98f4-48f9-bddd-6414867b10c8',
    constantValue: 'NEIGH_EIN2',
    name: 'عین ۲',
    aliases: ['عین دو', 'عین ۲'],
    region: 'منطقه ۶',
    regionConstantId: REGION_CONSTANT_IDS.REG_6,
    center: [31.34636, 48.59886],
    polygon: [
      [31.353, 48.59],
      [31.354, 48.598],
      [31.355, 48.606],
      [31.348, 48.6085],
      [31.341, 48.611],
      [31.3395, 48.603],
      [31.338, 48.595],
      [31.3455, 48.5925],
      [31.353, 48.59],
    ],
    description: 'مدخل غربی اهواز، جاده اهواز - سوسنگرد، اصناف خدماتی و فنی',
  },

  // --- منطقه ۷ ---
  {
    id: 'ameri',
    constantId: '494ca766-8a97-43a5-aa8f-0b03466eeea6',
    constantValue: 'NEIGH_AMERI_SHARIATI',
    name: 'عامری و شریعتی',
    aliases: ['عامری', 'شریعتی', 'کوی عامری', 'سی‌متری'],
    region: 'منطقه ۷',
    regionConstantId: REGION_CONSTANT_IDS.REG_7,
    center: [31.336, 48.694],
    polygon: [
      [31.332, 48.694],
      [31.334, 48.692],
      [31.336, 48.694],
      [31.338, 48.6975],
      [31.34, 48.701],
      [31.341, 48.703],
      [31.342, 48.705],
      [31.338, 48.703],
      [31.334, 48.701],
      [31.333, 48.6975],
      [31.332, 48.694],
    ],
    description: 'بافت کهن ساحلی شرق کارون، بقعه علی‌بن مهزیار اهوازی، خیابان شریعتی',
  },
  {
    id: 'hasirabad',
    constantId: '97773b0f-f8f8-4991-924d-bca14bc940cc',
    constantValue: 'NEIGH_HASIRABAD',
    name: 'حصیرآباد و منبع آب',
    aliases: ['حصیرآباد', 'حصیر آباد', 'منبع آب'],
    region: 'منطقه ۷',
    regionConstantId: REGION_CONSTANT_IDS.REG_7,
    center: [31.328, 48.712],
    polygon: [
      [31.334, 48.701],
      [31.331, 48.6995],
      [31.328, 48.698],
      [31.325, 48.6965],
      [31.322, 48.695],
      [31.322, 48.7035],
      [31.322, 48.712],
      [31.3235, 48.716],
      [31.325, 48.72],
      [31.3285, 48.721],
      [31.332, 48.722],
      [31.333, 48.717],
      [31.334, 48.712],
      [31.334, 48.7065],
      [31.334, 48.701],
    ],
    description: 'بلندی‌های شرقی اهواز، بلوار کارون، منبع آب و حصیرآباد',
  },
  {
    id: 'zeytoun_kargari',
    constantId: '06761836-854d-4a35-ae90-cfea6ca09e75',
    constantValue: 'NEIGH_ZEYTOON_KARGARI',
    name: 'زیتون کارگری و آسیاباد',
    aliases: ['زیتون کارگری', 'آسیاباد', 'آسیاباد'],
    region: 'منطقه ۷',
    regionConstantId: REGION_CONSTANT_IDS.REG_7,
    center: [31.342, 48.71],
    polygon: [
      [31.334, 48.701],
      [31.338, 48.703],
      [31.342, 48.705],
      [31.345, 48.7085],
      [31.348, 48.712],
      [31.3485, 48.717],
      [31.349, 48.722],
      [31.3405, 48.722],
      [31.332, 48.722],
      [31.333, 48.717],
      [31.334, 48.712],
      [31.334, 48.7065],
      [31.334, 48.701],
    ],
    description: 'بازارچه کارگری، کارگاه‌ها و مراکز فنی و خدماتی',
  },
  {
    id: 'soltan_manesh',
    constantId: '446c9800-310b-47ff-a776-0383970fa30e',
    constantValue: 'NEIGH_SOLTANMANESH',
    name: 'سلطان‌منش و چهارشیر',
    aliases: ['سلطان‌منش', 'سلطان منش', 'چهارشیر', 'شهید بندر'],
    region: 'منطقه ۷',
    regionConstantId: REGION_CONSTANT_IDS.REG_7,
    center: [31.334, 48.728],
    polygon: [
      [31.349, 48.722],
      [31.3465, 48.726],
      [31.344, 48.73],
      [31.342, 48.736],
      [31.34, 48.742],
      [31.335, 48.74],
      [31.33, 48.738],
      [31.331, 48.73],
      [31.332, 48.722],
      [31.3405, 48.722],
      [31.349, 48.722],
    ],
    description: 'میدان چهارشیر (شهید بندر)، تقاطع شریانی بلوار پاسداران و آیت‌الله بهبهانی',
  },

  // --- منطقه ۸ ---
  {
    id: 'sepidar',
    constantId: 'e37cfb8a-985d-4069-b0a0-3a81e39dd1e4',
    constantValue: 'NEIGH_SEPIDAR',
    name: 'سپیدار',
    aliases: ['کوی سپیدار', 'شهرک سپیدار'],
    region: 'منطقه ۸',
    regionConstantId: REGION_CONSTANT_IDS.REG_8,
    center: [31.30444, 48.73797],
    polygon: [
      [31.315, 48.718],
      [31.3145, 48.725],
      [31.314, 48.732],
      [31.3135, 48.737],
      [31.313, 48.742],
      [31.309, 48.7415],
      [31.305, 48.741],
      [31.3015, 48.7405],
      [31.298, 48.74],
      [31.2985, 48.734],
      [31.299, 48.728],
      [31.301, 48.724],
      [31.303, 48.72],
      [31.309, 48.719],
      [31.315, 48.718],
    ],
    description: 'شرق اهواز، بلوار معلم، مجتمع قضایی شهید باهنر و بازارچه سپیدار',
  },
  {
    id: 'kouy_bahonar',
    constantId: '4c525b96-435d-4fc1-8e4f-e937d72ed955',
    constantValue: 'NEIGH_KOOY_BAHONAR',
    name: 'کوی باهنر',
    aliases: ['باهنر', 'شهرک باهنر'],
    region: 'منطقه ۸',
    regionConstantId: REGION_CONSTANT_IDS.REG_8,
    center: [31.314, 48.752],
    polygon: [
      [31.313, 48.742],
      [31.315, 48.746],
      [31.317, 48.75],
      [31.3185, 48.755],
      [31.32, 48.76],
      [31.315, 48.7595],
      [31.31, 48.759],
      [31.307, 48.758],
      [31.304, 48.757],
      [31.301, 48.7485],
      [31.298, 48.74],
      [31.3015, 48.7405],
      [31.305, 48.741],
      [31.309, 48.7415],
      [31.313, 48.742],
    ],
    description: 'بلوار معلم و آرش، مراکز بزرگ عمده‌فروشی و پایانه‌های خدمات فنی',
  },
  {
    id: 'phase2_padad',
    constantId: '5279c4c7-96bf-448b-bf85-4e97fec6a96c',
    constantValue: 'NEIGH_PADAD_FAZ2',
    name: 'فاز ۲ پادادشهر',
    aliases: ['فاز دو پادادشهر', 'فاز 2 پادادشهر', 'بلوار قدس'],
    region: 'منطقه ۸',
    regionConstantId: REGION_CONSTANT_IDS.REG_8,
    center: [31.289, 48.706],
    polygon: [
      [31.301, 48.6945],
      [31.301, 48.705],
      [31.303, 48.716],
      [31.2975, 48.718],
      [31.292, 48.72],
      [31.287, 48.719],
      [31.282, 48.718],
      [31.2835, 48.7115],
      [31.285, 48.705],
      [31.29, 48.7],
      [31.295, 48.6955],
      [31.298, 48.695],
      [31.301, 48.6945],
    ],
    description: 'جنوب پادادشهر، بلوار قدس و فاز ۲ مسکونی و تجاری',
  },
  {
    id: 'resalat',
    constantId: '3ea632ef-d470-4fa0-9178-ec84dcc8c382',
    constantValue: 'NEIGH_KOOY_RESALAT',
    name: 'کوی رسالت',
    aliases: ['رسالت', 'میدان رازی'],
    region: 'منطقه ۸',
    regionConstantId: REGION_CONSTANT_IDS.REG_8,
    center: [31.297, 48.754],
    polygon: [
      [31.32, 48.76],
      [31.321, 48.765],
      [31.322, 48.77],
      [31.316, 48.771],
      [31.31, 48.772],
      [31.304, 48.771],
      [31.296, 48.77],
      [31.296, 48.752],
      [31.304, 48.757],
      [31.307, 48.758],
      [31.31, 48.759],
      [31.315, 48.7595],
      [31.32, 48.76],
    ],
    description: 'جنوب کوی باهنر، میدان رازی و بازارچه‌های صنفی رسالت',
  },
  {
    id: 'mahdis',
    constantId: '9a61d356-b2c9-4920-8706-6ba4592f916c',
    constantValue: 'NEIGH_KOOY_MAHDIS',
    name: 'کوی مهدیس و بنکداران',
    aliases: ['مهدیس', 'کوی مهدیس', 'بنکداران'],
    region: 'منطقه ۸',
    regionConstantId: REGION_CONSTANT_IDS.REG_8,
    center: [31.278, 48.742],
    polygon: [
      [31.285, 48.705],
      [31.2835, 48.7115],
      [31.282, 48.718],
      [31.2835, 48.729],
      [31.285, 48.74],
      [31.2775, 48.7475],
      [31.27, 48.755],
      [31.2675, 48.745],
      [31.265, 48.735],
      [31.2675, 48.725],
      [31.27, 48.715],
      [31.2775, 48.71],
      [31.285, 48.705],
    ],
    description: 'جنوب شرقی اهواز، مجتمع عظیم بنکداران مواد غذایی خوزستان و انبارهای کالا',
  },
  {
    id: 'sanaye_foolad',
    constantId: '8c5e3d12-f501-4027-b7a7-8400aa5a1e8d',
    constantValue: 'NEIGH_SANAYE_FOOLAD',
    name: 'صنایع فولاد و آریاشهر',
    aliases: ['صنایع فولاد', 'فولاد', 'آریاشهر', 'شهرک صنعتی ۳'],
    region: 'منطقه ۸',
    regionConstantId: REGION_CONSTANT_IDS.REG_8,
    center: [31.298, 48.782],
    polygon: [
      [31.31, 48.772],
      [31.3125, 48.7835],
      [31.315, 48.795],
      [31.3, 48.7965],
      [31.285, 48.798],
      [31.2825, 48.784],
      [31.28, 48.77],
      [31.296, 48.77],
      [31.304, 48.771],
      [31.31, 48.772],
    ],
    description: 'کریدور شرقی اهواز، شرکت فولاد خوزستان و شهرک صنعتی شماره ۳',
  },
];

export const placeCenterMap: Record<string, [number, number]> = Object.fromEntries(
  ahvazNeighborhoods.map((n) => [n.name, n.center]),
);

/**
 * Normalizes Persian text (digits, Arabic characters, ZWNJ, punctuation) for resilient constant matching.
 */
export function normalizeNeighborhoodName(value: string): string {
  if (!value) return '';
  return normalizeDigits(cleanPersianText(value))
    .replace(/\u200c/g, '')
    .replace(/\u0640/g, '')
    .replace(/[()«»\-ـ،,.]/g, ' ')
    .replace(/\s+/g, ' ')
    .trim()
    .toLowerCase();
}

export function isValidCoordinate(
  lat: number | null | undefined,
  lng: number | null | undefined,
): boolean {
  if (typeof lat !== 'number' || typeof lng !== 'number') return false;
  if (!Number.isFinite(lat) || !Number.isFinite(lng)) return false;
  if (lat === 0 && lng === 0) return false;
  return lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180;
}

export function isInAhvazBounds(lat: number, lng: number): boolean {
  return (
    isValidCoordinate(lat, lng) &&
    lat >= 31.15 &&
    lat <= 31.5 &&
    lng >= 48.45 &&
    lng <= 48.9
  );
}

export function isPointInPolygon(
  point: [number, number],
  polygon: [number, number][],
): boolean {
  const x = point[0];
  const y = point[1];
  let inside = false;
  for (let i = 0, j = polygon.length - 1; i < polygon.length; j = i++) {
    const ptI = polygon[i];
    const ptJ = polygon[j];
    if (!ptI || !ptJ) continue;
    const xi = ptI[0];
    const yi = ptI[1];
    const xj = ptJ[0];
    const yj = ptJ[1];
    const intersect =
      yi > y !== yj > y && x < ((xj - xi) * (y - yi)) / (yj - yi) + xi;
    if (intersect) inside = !inside;
  }
  return inside;
}

export function findNeighborhoodByCoords(
  lat: number,
  lng: number,
): AhvazNeighborhood | undefined {
  if (!isValidCoordinate(lat, lng)) return undefined;
  const pt: [number, number] = [lat, lng];
  const insideMatch = ahvazNeighborhoods.find((n) => isPointInPolygon(pt, n.polygon));
  if (insideMatch) {
    return insideMatch;
  }
  let nearest: AhvazNeighborhood | undefined;
  let minDistance = Infinity;
  for (const n of ahvazNeighborhoods) {
    const dLat = n.center[0] - lat;
    const dLng = n.center[1] - lng;
    const distSq = dLat * dLat + dLng * dLng;
    if (distSq < minDistance) {
      minDistance = distSq;
      nearest = n;
    }
  }
  return nearest;
}

/**
 * Matches a neighborhood ID, ConstantValue, or Persian name against the 40 tblConstant neighborhoods.
 */
export function matchNeighborhoodByName(
  nameOrId: string | null | undefined,
  constants?: ReadonlyArray<ConstantLookupLike>,
): AhvazNeighborhood | undefined {
  if (!nameOrId) return undefined;
  const raw = nameOrId.trim();
  if (!raw) return undefined;
  const lowerRaw = raw.toLowerCase();

  // Direct GUID or ConstantValue match
  const byId = ahvazNeighborhoods.find(
    (n) =>
      n.constantId.toLowerCase() === lowerRaw ||
      n.id.toLowerCase() === lowerRaw ||
      n.constantValue.toLowerCase() === lowerRaw,
  );
  if (byId) return byId;

  // Dynamic constant lookup if caller supplied tblConstant items
  if (constants && constants.length > 0) {
    const constantMatch = constants.find((c) => c.id.toLowerCase() === lowerRaw);
    if (constantMatch) {
      return matchNeighborhoodByName(constantMatch.title);
    }
  }

  const target = normalizeNeighborhoodName(raw);
  if (!target) return undefined;

  // Exact normalized title/alias match
  for (const n of ahvazNeighborhoods) {
    if (normalizeNeighborhoodName(n.name) === target) return n;
    if (n.aliases.some((a) => normalizeNeighborhoodName(a) === target)) return n;
  }

  // Partial containment match (longest match wins to avoid false positives like فاز ۱ / فاز ۲)
  let bestMatch: AhvazNeighborhood | undefined;
  let bestScore = 0;

  for (const n of ahvazNeighborhoods) {
    const candidates = [n.name, ...n.aliases].map(normalizeNeighborhoodName);
    for (const c of candidates) {
      if (!c) continue;
      if (target.includes(c) || c.includes(target)) {
        const score = Math.min(target.length, c.length);
        if (score > bestScore) {
          bestScore = score;
          bestMatch = n;
        }
      }
    }
  }

  return bestMatch;
}

export function matchConstantNeighborhoodId(
  nameOrNeighbourhood: string | null | undefined,
  constants?: ReadonlyArray<ConstantLookupLike>,
): string | undefined {
  if (!nameOrNeighbourhood) return undefined;

  if (constants && constants.length > 0) {
    const target = normalizeNeighborhoodName(nameOrNeighbourhood);
    const liveExact = constants.find(
      (c) =>
        c.id.toLowerCase() === nameOrNeighbourhood.trim().toLowerCase() ||
        normalizeNeighborhoodName(c.title) === target,
    );
    if (liveExact) return liveExact.id;
  }

  const matched = matchNeighborhoodByName(nameOrNeighbourhood, constants);
  if (!matched) return undefined;

  if (constants && constants.length > 0) {
    const matchedNorm = normalizeNeighborhoodName(matched.name);
    const liveItem = constants.find(
      (c) =>
        c.id.toLowerCase() === matched.constantId.toLowerCase() ||
        c.constantValue === matched.constantValue ||
        normalizeNeighborhoodName(c.title) === matchedNorm,
    );
    if (liveItem) return liveItem.id;
  }

  return matched.constantId;
}

/**
 * Merges live tblConstant records with local accurate polygon geometry so dynamic IDs/titles stay synced.
 */
export function resolveAhvazNeighborhoods(
  constants?: ReadonlyArray<ConstantLookupLike>,
): AhvazNeighborhood[] {
  if (!constants || constants.length === 0) return ahvazNeighborhoods;

  return ahvazNeighborhoods.map((item) => {
    const itemNorm = normalizeNeighborhoodName(item.name);
    const live = constants.find(
      (c) =>
        c.id.toLowerCase() === item.constantId.toLowerCase() ||
        c.constantValue === item.constantValue ||
        normalizeNeighborhoodName(c.title) === itemNorm,
    );
    if (!live) return item;
    return {
      ...item,
      constantId: live.id,
      constantValue: live.constantValue || item.constantValue,
      name: live.title || item.name,
    };
  });
}

function interpolateHex(hexA: string, hexB: string, t: number): string {
  const clamped = Math.max(0, Math.min(1, t));
  const a = parseInt(hexA.slice(1), 16);
  const b = parseInt(hexB.slice(1), 16);
  const r1 = (a >> 16) & 255;
  const g1 = (a >> 8) & 255;
  const b1 = a & 255;
  const r2 = (b >> 16) & 255;
  const g2 = (b >> 8) & 255;
  const b2 = b & 255;
  const r = Math.round(r1 + (r2 - r1) * clamped);
  const g = Math.round(g1 + (g2 - g1) * clamped);
  const bl = Math.round(b1 + (b2 - b1) * clamped);
  return `#${((1 << 24) + (r << 16) + (g << 8) + bl).toString(16).slice(1)}`;
}

/**
 * Continuous Blue (#2563eb) to Red (#ef4444) heat spectrum interpolator.
 * Strictly avoids green hues so green remains reserved for unit markers and assigned regions.
 */
export function getHeatSpectrumColor(ratio: number): string {
  const r = Number.isFinite(ratio) ? Math.max(0, Math.min(1, ratio)) : 0;
  if (r <= 0.35) {
    return interpolateHex('#2563eb', '#0ea5e9', r / 0.35);
  }
  if (r <= 0.7) {
    return interpolateHex('#0ea5e9', '#f97316', (r - 0.35) / 0.35);
  }
  return interpolateHex('#f97316', '#ef4444', (r - 0.7) / 0.3);
}

export function getNeighborhoodHeatStyle(count: number, maxCount: number): HeatStyleResult {
  const safeCount = Math.max(0, count);
  const ratio = maxCount > 0 && safeCount > 0 ? Math.min(1, safeCount / maxCount) : 0;
  const color = getHeatSpectrumColor(ratio);
  const borderColor = ratio > 0.65 ? '#dc2626' : ratio > 0.35 ? '#ea580c' : '#1d4ed8';
  const fillOpacity = safeCount === 0 ? 0.2 : 0.25 + ratio * 0.3;
  const label =
    safeCount === 0
      ? 'بدون مأموریت (خلوت)'
      : ratio >= 0.75
        ? 'بیشترین تراکم مأموریت'
        : ratio >= 0.4
          ? 'تراکم متوسط رو به بالا'
          : 'تراکم کم';

  return { ratio, color, borderColor, fillOpacity, label };
}

export function getRegionalAssignmentColor(hasInspector: boolean): RegionalColorStyle {
  if (hasInspector) {
    return {
      fillColor: REGIONAL_COLORS.assigned,
      strokeColor: '#15803d',
      fillOpacity: 0.34,
      label: 'دارای مامور تخصیص‌یافته',
    };
  }
  return {
    fillColor: REGIONAL_COLORS.unassigned,
    strokeColor: '#1d4ed8',
    fillOpacity: 0.26,
    label: 'بدون مامور تخصیص‌یافته',
  };
}

/**
 * Generates Neshan Maps external navigation URL (no Google Maps).
 */
export function buildNeshanRoutingUrl(
  destLat: number,
  destLng: number,
  originLat?: number,
  originLng?: number,
): string {
  if (
    typeof originLat === 'number' &&
    typeof originLng === 'number' &&
    isValidCoordinate(originLat, originLng)
  ) {
    return `https://neshan.org/maps/routing?origin=${originLat},${originLng}&destination=${destLat},${destLng}`;
  }
  return `https://neshan.org/maps/routing?destination=${destLat},${destLng}`;
}

export function getUnitLatLng(unit: {
  id?: number | string | null | undefined;
  name?: string | null | undefined;
  region?: string | null | undefined;
  address?: string | null | undefined;
  latitude?: number | null | undefined;
  longitude?: number | null | undefined;
  x?: number | null | undefined;
  y?: number | null | undefined;
}): [number, number] {
  const lat = typeof unit.latitude === 'number' && isValidCoordinate(unit.latitude, unit.longitude)
    ? unit.latitude
    : (typeof unit.x === 'number' && isValidCoordinate(unit.x, unit.y) ? unit.x : null);
  const lng = typeof unit.longitude === 'number' && isValidCoordinate(unit.latitude, unit.longitude)
    ? unit.longitude
    : (typeof unit.y === 'number' && isValidCoordinate(unit.x, unit.y) ? unit.y : null);

  if (lat !== null && lng !== null) {
    return [lat, lng];
  }

  const searchTxt = `${unit.region || ''} ${unit.address || ''} ${unit.name || ''}`;
  for (const n of ahvazNeighborhoods) {
    if (searchTxt.includes(n.name)) {
      return n.center;
    }
  }

  return AHVAZ_CENTER;
}

export function getMissionLatLng(mission: {
  id?: number | string | null | undefined;
  targetUnit?: string | null | undefined;
  place?: string | null | undefined;
  region?: string | null | undefined;
  latitude?: number | null | undefined;
  longitude?: number | null | undefined;
  x?: number | null | undefined;
  y?: number | null | undefined;
}): [number, number] {
  const lat = typeof mission.latitude === 'number' && isValidCoordinate(mission.latitude, mission.longitude)
    ? mission.latitude
    : (typeof mission.x === 'number' && isValidCoordinate(mission.x, mission.y) ? mission.x : null);
  const lng = typeof mission.longitude === 'number' && isValidCoordinate(mission.latitude, mission.longitude)
    ? mission.longitude
    : (typeof mission.y === 'number' && isValidCoordinate(mission.x, mission.y) ? mission.y : null);

  if (lat !== null && lng !== null) {
    return [lat, lng];
  }

  const searchTxt = `${mission.region || ''} ${mission.place || ''} ${mission.targetUnit || ''}`;
  for (const n of ahvazNeighborhoods) {
    if (searchTxt.includes(n.name)) {
      return n.center;
    }
  }

  return AHVAZ_CENTER;
}

export function navigateToLocation(
  destLat: number,
  destLng: number,
  onNotify?: (msg: string) => void,
  originLat?: number,
  originLng?: number,
): void {
  if (
    typeof originLat === 'number' &&
    typeof originLng === 'number' &&
    isValidCoordinate(originLat, originLng)
  ) {
    const url = buildNeshanRoutingUrl(destLat, destLng, originLat, originLng);
    window.open(url, Capacitor.isNativePlatform() ? '_system' : '_blank', 'noopener,noreferrer');
    return;
  }

  if (onNotify) {
    onNotify('در حال اتصال به مسیریاب نشان...');
  }

  window.open(
    buildNeshanRoutingUrl(destLat, destLng),
    Capacitor.isNativePlatform() ? '_system' : '_blank',
    'noopener,noreferrer',
  );
}
