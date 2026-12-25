export type ItemIcon =
  | "sofaBed" | "doubleBed" | "singleBed"
  | "bidet" | "shower" | "toilet" | "hotWater" | "hairDryer" | "soap" | "shampoo"
  | "fridge" | "microwave" | "stove" | "kettle" | "dishes"
  | "view" | "yard" | "wifi" | "tv" | "washer" | "iron" | "parking" | "heating" | "other";

/** The first match wins: "divan-çarpayı" is a sofa bed, "gigiyenik duş" is not the shower. */
const WORDS: [ItemIcon, string[]][] = [
  ["sofaBed", ["divan", "sofa", "диван"]],
  ["doubleBed", ["ikinəfərlik", "double bed", "двуспальн"]],
  ["singleBed", ["təknəfərlik", "single bed", "односпальн"]],
  ["bidet", ["gigiyenik", "bide", "гигиенич", "биде"]],
  ["shampoo", ["şampun", "shampoo", "шампун"]],
  ["shower", ["duş", "shower", "душ"]],
  ["toilet", ["tualet", "toilet", "туалет"]],
  ["hotWater", ["isti su", "hot water", "горячая вода"]],
  ["hairDryer", ["fen", "hair dryer", "фен"]],
  ["soap", ["sabun", "soap", "мыло"]],
  ["fridge", ["soyuducu", "refrigerator", "fridge", "холодильник"]],
  ["microwave", ["mikrodalğa", "microwave", "микроволнов"]],
  ["stove", ["plitə", "stove", "плита"]],
  ["kettle", ["çaydan", "kettle", "чайник"]],
  ["dishes", ["qab-qacaq", "cookware", "dishes", "посуда"]],
  ["view", ["mənzərə", "view", "вид на"]],
  ["yard", ["həyət", "yard", "двор"]],
  ["wifi", ["wi-fi", "wifi"]],
  ["tv", ["tv", "televizor", "телевизор"]],
  ["washer", ["paltaryuyan", "washing machine", "стиральн"]],
  ["iron", ["ütü", "iron", "утюг"]],
  ["parking", ["parkinq", "parking", "парков"]],
  ["heating", ["isitmə", "heating", "отоплен"]],
];

/** The panel can change the texts, so the icon follows the words. */
export function itemIcon(text: string): ItemIcon {
  // "İ" becomes "i" and a separate dot in lower case.
  const lower = text.toLowerCase().replaceAll("\u0307", "");
  return WORDS.find(([, words]) => words.some(word => lower.includes(word)))?.[0] ?? "other";
}

export const isBed = (text: string) => ["sofaBed", "doubleBed", "singleBed"].includes(itemIcon(text));
