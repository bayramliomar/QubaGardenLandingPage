import type { Channel, Unit } from "./api";
import { t } from "./i18n";

const UNITS = { floor1: "1-ci mərtəbə", floor2: "2-ci mərtəbə", wholeHouse: "Bütöv ev" } as const;

export const unitName = (unit: Unit) => t(UNITS[unit]);
export const channelName = (channel: Channel) =>
  ({ airbnb: "Airbnb", booking: "Booking.com", vrbo: "VRBO", direct: t("Birbaşa") })[channel];
