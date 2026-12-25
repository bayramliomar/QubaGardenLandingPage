import { Fragment } from "react";
import {
  BedDouble, BedSingle, Check, Coffee, CookingPot, Droplets, Flame, Heater, Milk, Microwave, Mountain, Refrigerator,
  Shirt, ShowerHead, Sofa, SoapDispenserDroplet, SquareParking, Thermometer, Toilet, Trees, Tv, WashingMachine, Wifi, Wind,
  type LucideIcon,
} from "lucide-react";
import { PhotoStrip } from "@/PhotoStrip";
import { isBed, itemIcon, type ItemIcon } from "@/itemIcon";

const ICONS: Record<ItemIcon, LucideIcon> = {
  sofaBed: Sofa, doubleBed: BedDouble, singleBed: BedSingle,
  bidet: Droplets, shower: ShowerHead, toilet: Toilet, hotWater: Thermometer, hairDryer: Wind, soap: SoapDispenserDroplet, shampoo: Milk,
  fridge: Refrigerator, microwave: Microwave, stove: Flame, kettle: Coffee, dishes: CookingPot,
  view: Mountain, yard: Trees, wifi: Wifi, tv: Tv, washer: WashingMachine, iron: Shirt, parking: SquareParking, heating: Heater,
  other: Check,
};

/** One soft frame for every room, so its name, things and pictures read as one. */
const FRAME = "rounded-2xl bg-[color-mix(in_srgb,var(--color-primary)_6%,var(--color-background))] shadow-[0_1px_8px_rgb(0_0_0/0.04)]";

interface Room { name: string; items: readonly string[] }
interface Floor { title: string; guests: string; summary: readonly string[]; rooms: readonly Room[]; amenities: readonly string[] }

function Item({ text }: { text: string }) {
  const Icon = ICONS[itemIcon(text)];
  return (
    <li className="flex items-center gap-3 text-sm">
      <Icon className="h-7 w-7 shrink-0 text-primary" strokeWidth={1.5} aria-hidden />{text}
    </li>
  );
}

function Badge({ text }: { text: string }) {
  const Icon = ICONS[itemIcon(text)];
  return (
    <li className="flex items-center gap-1.5 rounded-full border border-primary/15 bg-background px-3 py-1.5 text-[13px] leading-tight">
      <Icon className="h-4 w-4 shrink-0 text-primary" strokeWidth={1.5} aria-hidden />{text}
    </li>
  );
}

/** On a narrow screen the line breaks between the parts, not between a number and its word. */
const summaryLine = ({ guests, summary }: { guests: string; summary: readonly string[] }) =>
  [guests, ...summary].map(part => part.replaceAll(" ", "\u00a0")).join(" · ");

const sleepingRooms = (floor: Floor) => floor.rooms.filter(room => room.items.some(isBed));

/** Where everyone sleeps comes first, then what else the floor has. Every room reads the same way: name, things, pictures. */
export function FloorDetails({ floor, photos }: { floor: Floor; photos: readonly (readonly string[])[] }) {
  const sleeping = sleepingRooms(floor);
  const others = floor.rooms.filter(room => !sleeping.includes(room));
  // Cards stand in pairs: a sleeping room left without a pair gets the shortest other room, so neither card has a gap.
  if (sleeping.length % 2 === 1 && others.length > 0) {
    const shortest = others.reduce((least, room) => room.items.length < least.items.length ? room : least);
    others.splice(others.indexOf(shortest), 1);
    others.unshift(shortest);
  }
  const rooms = [...sleeping, ...others];
  return (
    <>
      <div>
        <h3 className="lining-nums text-2xl sm:text-3xl font-serif">{floor.title}</h3>
        <p className="mt-2 font-medium text-primary">{summaryLine(floor)}</p>
      </div>
      <div className="grid gap-3 sm:grid-cols-2 md:grid-cols-1 lg:grid-cols-2">
        {rooms.map((room, index) => (
          <div key={index} className={`flex flex-col gap-4 p-4 sm:odd:nth-last-2:col-span-2 md:odd:nth-last-2:col-span-1 lg:odd:nth-last-2:col-span-2 ${FRAME}`}>
            <h4 className="font-sans font-semibold">{room.name}</h4>
            {sleeping.includes(room)
              ? <ul className="space-y-2">{room.items.map(item => <Item key={item} text={item} />)}</ul>
              : <Badges items={room.items} />}
            <div className="mt-auto"><PhotoStrip name={room.name} photos={photos[floor.rooms.indexOf(room)] ?? []} /></div>
          </div>
        ))}
        <div className={`p-4 sm:col-span-2 md:col-span-1 lg:col-span-2 ${FRAME}`}><Badges items={floor.amenities} /></div>
      </div>
    </>
  );
}

function Badges({ items }: { items: readonly string[] }) {
  return <ul className="flex flex-wrap gap-2">{items.map(item => <Badge key={item} text={item} />)}</ul>;
}

interface Whole { title: string; total: string; guests: string; summary: readonly string[]; beds: readonly string[] }

/** First floor + second floor = the whole house, with every bed in its place. */
export function WholeHouse({ whole, floors }: { whole: Whole; floors: readonly [Floor, Floor] }) {
  return (
    <div>
      <h3 className="mb-6 text-center text-2xl sm:text-3xl font-serif">{whole.title}</h3>
      <div className="grid items-stretch gap-3 md:grid-cols-[1fr_auto_1fr]">
        {floors.map((floor, index) => (
          <Fragment key={index}>
            {index > 0 && <Sign>+</Sign>}
            <div className={`p-5 sm:p-6 ${FRAME}`}>
              <h4 className="font-sans text-lg font-semibold">{floor.title}</h4>
              <p className="mt-1 text-sm font-medium text-primary">{floor.guests}</p>
              <div className="mt-4 space-y-4">
                {sleepingRooms(floor).map((room, roomIndex) => (
                  <div key={roomIndex}>
                    <h5 className="font-sans mb-2 text-sm text-muted-foreground">{room.name}</h5>
                    <ul className="space-y-2">{room.items.map(item => <Item key={item} text={item} />)}</ul>
                  </div>
                ))}
              </div>
            </div>
          </Fragment>
        ))}
      </div>
      <div className="py-3"><Sign>=</Sign></div>
      <div className="rounded-2xl bg-primary/10 p-5 text-center sm:p-6">
        <h4 className="font-sans text-lg font-semibold">{whole.total}</h4>
        <p className="mt-1 font-medium text-primary">{summaryLine(whole)}</p>
        <ul className="mt-4 flex flex-col items-start gap-3 text-left sm:flex-row sm:flex-wrap sm:justify-center sm:gap-x-8">
          {whole.beds.map(item => <Item key={item} text={item} />)}
        </ul>
      </div>
    </div>
  );
}

function Sign({ children }: { children: string }) {
  return <div className="flex items-center justify-center text-3xl font-light text-secondary">{children}</div>;
}
