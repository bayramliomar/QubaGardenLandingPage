export type ItemIcon =
  | "sofaBed" | "doubleBed" | "singleBed"
  | "bidet" | "shower" | "toilet" | "hotWater" | "hairDryer" | "soap" | "shampoo"
  | "fridge" | "microwave" | "stove" | "kettle" | "dishes"
  | "view" | "yard" | "wifi" | "tv" | "washer" | "iron" | "parking" | "heating" | "other";

/** The first match wins: "divan-çarpayı" is a sofa bed, "gigiyenik duş" is not the shower. */
const WORDS: [ItemIcon, string[]][] = [
  ["sofaBed", ["divan", "sofa", "диван", "أريكة سرير"]],
  ["doubleBed", ["ikinəfərlik", "double bed", "двуспальн", "matrimonial", "مزدوج"]],
  ["singleBed", ["təknəfərlik", "single bed", "односпальн", "letto singolo", "letti singoli", "فردي"]],
  ["bidet", ["gigiyenik", "bide", "гигиенич", "биде", "شطاف"]],
  ["shampoo", ["şampun", "shampoo", "шампун", "شامبو"]],
  ["shower", ["duş", "shower", "душ", "doccia", "دش"]],
  ["toilet", ["tualet", "toilet", "туалет", "wc", "مرحاض"]],
  ["hotWater", ["isti su", "hot water", "горячая вода", "acqua calda", "ماء ساخن"]],
  ["hairDryer", ["fen", "hair dryer", "фен", "asciugacapelli", "مجفف شعر"]],
  ["soap", ["sabun", "soap", "мыло", "sapone", "صابون"]],
  ["fridge", ["soyuducu", "refrigerator", "fridge", "холодильник", "frigorifero", "ثلاجة"]],
  ["microwave", ["mikrodalğa", "microwave", "микроволнов", "microonde", "ميكروويف"]],
  ["stove", ["plitə", "stove", "плита", "piano cottura", "موقد"]],
  ["kettle", ["çaydan", "kettle", "чайник", "bollitore", "غلاية"]],
  ["dishes", ["qab-qacaq", "cookware", "dishes", "посуда", "stoviglie", "أواني"]],
  ["view", ["mənzərə", "view", "вид на", "vista", "إطلالة"]],
  ["yard", ["həyət", "yard", "двор", "cortile", "فناء"]],
  ["wifi", ["wi-fi", "wifi"]],
  ["tv", ["tv", "televizor", "телевизор", "تلفاز"]],
  ["washer", ["paltaryuyan", "washing machine", "стиральн", "lavatrice", "غسالة"]],
  ["iron", ["ütü", "iron", "утюг", "ferro da stiro", "مكواة"]],
  ["parking", ["parkinq", "parking", "парков", "parcheggio", "موقف سيارات"]],
  ["heating", ["isitmə", "heating", "отоплен", "riscaldamento", "تدفئة"]],
];

/** The panel can change the texts, so the icon follows the words. */
export function itemIcon(text: string): ItemIcon {
  // "İ" becomes "i" and a separate dot in lower case.
  const lower = text.toLowerCase().replaceAll("\u0307", "");
  return WORDS.find(([, words]) => words.some(word => lower.includes(word)))?.[0] ?? "other";
}

export const isBed = (text: string) => ["sofaBed", "doubleBed", "singleBed"].includes(itemIcon(text));
