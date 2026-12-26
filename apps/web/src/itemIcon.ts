export type ItemIcon =
  | "sofaBed" | "doubleBed" | "singleBed"
  | "bidet" | "shower" | "toilet" | "hotWater" | "hairDryer" | "soap" | "shampoo"
  | "fridge" | "microwave" | "stove" | "kettle" | "dishes"
  | "view" | "yard" | "wifi" | "tv" | "washer" | "iron" | "parking" | "heating" | "other";

/** The first match wins: "divan-çarpayı" is a sofa bed, "gigiyenik duş" is not the shower. */
const WORDS: [ItemIcon, string[]][] = [
  ["sofaBed", ["divan", "sofa", "диван"]],
  ["doubleBed", ["ikinəfərlik", "double bed", "двуспальн", "matrimonial"]],
  ["singleBed", ["təknəfərlik", "single bed", "односпальн", "letto singolo", "letti singoli"]],
  ["bidet", ["gigiyenik", "bide", "гигиенич", "биде"]],
  ["shampoo", ["şampun", "shampoo", "шампун"]],
  ["shower", ["duş", "shower", "душ", "doccia"]],
  ["toilet", ["tualet", "toilet", "туалет", "wc"]],
  ["hotWater", ["isti su", "hot water", "горячая вода", "acqua calda"]],
  ["hairDryer", ["fen", "hair dryer", "фен", "asciugacapelli"]],
  ["soap", ["sabun", "soap", "мыло", "sapone"]],
  ["fridge", ["soyuducu", "refrigerator", "fridge", "холодильник", "frigorifero"]],
  ["microwave", ["mikrodalğa", "microwave", "микроволнов", "microonde"]],
  ["stove", ["plitə", "stove", "плита", "piano cottura"]],
  ["kettle", ["çaydan", "kettle", "чайник", "bollitore"]],
  ["dishes", ["qab-qacaq", "cookware", "dishes", "посуда", "stoviglie"]],
  ["view", ["mənzərə", "view", "вид на", "vista"]],
  ["yard", ["həyət", "yard", "двор", "cortile"]],
  ["wifi", ["wi-fi", "wifi"]],
  ["tv", ["tv", "televizor", "телевизор"]],
  ["washer", ["paltaryuyan", "washing machine", "стиральн", "lavatrice"]],
  ["iron", ["ütü", "iron", "утюг", "ferro da stiro"]],
  ["parking", ["parkinq", "parking", "парков", "parcheggio"]],
  ["heating", ["isitmə", "heating", "отоплен", "riscaldamento"]],
];

/** The panel can change the texts, so the icon follows the words. */
export function itemIcon(text: string): ItemIcon {
  // "İ" becomes "i" and a separate dot in lower case.
  const lower = text.toLowerCase().replaceAll("\u0307", "");
  return WORDS.find(([, words]) => words.some(word => lower.includes(word)))?.[0] ?? "other";
}

export const isBed = (text: string) => ["sofaBed", "doubleBed", "singleBed"].includes(itemIcon(text));
