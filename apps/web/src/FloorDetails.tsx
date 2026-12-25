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

function Item({ text, large = false }: { text: string; large?: boolean }) {
  const Icon = ICONS[itemIcon(text)];
  return (
    <li className={`flex items-center text-sm ${large ? "gap-3" : "gap-2"}`}>
      <Icon className={`shrink-0 text-primary ${large ? "w-7 h-7" : "w-4 h-4"}`} strokeWidth={1.5} aria-hidden />{text}
    </li>
  );
}

/** On a narrow screen the line breaks between the parts, not between a number and its word. */
const summaryLine = ({ guests, summary }: { guests: string; summary: readonly string[] }) =>
  [guests, ...summary].map(part => part.replaceAll(" ", "\u00a0")).join(" · ");

const sleepingRooms = (floor: Floor) => floor.rooms.filter(room => room.items.some(isBed));

/** Where everyone sleeps comes first, then what else the floor has. */
export function FloorDetails({ floor, photos }: { floor: Floor; photos: readonly (readonly string[])[] }) {
  const sleeping = sleepingRooms(floor);
  const others = floor.rooms.filter(room => !sleeping.includes(room));
  const strip = (room: Room) => <PhotoStrip name={room.name} photos={photos[floor.rooms.indexOf(room)] ?? []} />;
  return (
    <>
      <div>
        <h3 className="lining-nums text-2xl sm:text-3xl font-serif">{floor.title}</h3>
        <p className="mt-2 font-medium text-primary">{summaryLine(floor)}</p>
      </div>
      <div className="grid gap-3 sm:grid-cols-2">
        {sleeping.map((room, index) => {
          const alone = index % 2 === 0 && index === sleeping.length - 1;
          return (
            <div key={index} className={`flex flex-col gap-4 p-4 ${alone ? "sm:col-span-2 sm:flex-row sm:items-center sm:justify-between" : ""} ${FRAME}`}>
              <div>
                <h4 className="mb-3 font-sans font-semibold">{room.name}</h4>
                <ul className="space-y-2">{room.items.map(item => <Item key={item} text={item} large />)}</ul>
              </div>
              <div className={alone ? "" : "mt-auto"}>{strip(room)}</div>
            </div>
          );
        })}
        {others.map((room, index) => (
          <div key={index} className={`p-4 sm:col-span-2 ${FRAME}`}>
            <div className="mb-3 flex items-center justify-between gap-3">
              <h4 className="font-sans font-semibold">{room.name}</h4>
              {strip(room)}
            </div>
            <ul className="flex flex-wrap gap-x-5 gap-y-2">{room.items.map(item => <Item key={item} text={item} />)}</ul>
          </div>
        ))}
        <ul className={`flex flex-wrap gap-x-5 gap-y-2 p-4 sm:col-span-2 ${FRAME}`}>
          {floor.amenities.map(item => <Item key={item} text={item} />)}
        </ul>
      </div>
    </>
  );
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
                    <ul className="space-y-2">{room.items.map(item => <Item key={item} text={item} large />)}</ul>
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
          {whole.beds.map(item => <Item key={item} text={item} large />)}
        </ul>
      </div>
    </div>
  );
}

function Sign({ children }: { children: string }) {
  return <div className="flex items-center justify-center text-3xl font-light text-secondary">{children}</div>;
}
