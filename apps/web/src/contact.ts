/** The numbers the site has when the panel changed nothing. */
export const defaultContact = { phone: "+994556673067", whatsapp: "+994556673067" };
export type Contact = typeof defaultContact;

const NUMBER = /^\+[1-9]\d{7,14}$/;

/** The panel's numbers; a malformed one is ignored, a guest must always reach someone. */
export function contactFrom(changes: Record<string, string>): Contact {
  const pick = (name: keyof Contact) => {
    const changed = changes[`all.contact.${name}`];
    return changed !== undefined && NUMBER.test(changed) ? changed : defaultContact[name];
  };
  return { phone: pick("phone"), whatsapp: pick("whatsapp") };
}
