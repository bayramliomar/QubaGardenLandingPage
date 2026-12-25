import { t } from "./i18n";

const MAX_SIDE = 2000;
const MAX_VIDEO_BYTES = 300 * 1024 * 1024;

/**
 * Shrinks a photo before upload. Redrawing also drops its hidden data, such as
 * the place and time it was taken.
 */
async function shrinkImage(file: File): Promise<Blob> {
  let bitmap: ImageBitmap;
  try {
    bitmap = await createImageBitmap(file);
  } catch {
    throw new Error(t("“{name}” açılmadı. JPG və ya PNG şəkil seçin.", { name: file.name }));
  }
  const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));
  const canvas = document.createElement("canvas");
  canvas.width = Math.round(bitmap.width * scale);
  canvas.height = Math.round(bitmap.height * scale);
  canvas.getContext("2d")!.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();
  const blob = await new Promise<Blob | null>(resolve => canvas.toBlob(resolve, "image/jpeg", 0.85));
  if (!blob) throw new Error(t("“{name}” hazırlanmadı.", { name: file.name }));
  return blob;
}

export async function prepareFile(file: File): Promise<Blob> {
  if (file.type.startsWith("image/") || /\.hei[cf]$/i.test(file.name)) return shrinkImage(file);
  if (file.type !== "video/mp4") throw new Error(t("“{name}” uyğun deyil. Video MP4 olmalıdır.", { name: file.name }));
  if (file.size > MAX_VIDEO_BYTES) throw new Error(t("“{name}” çox böyükdür. Ən çox 300 MB olar.", { name: file.name }));
  return file;
}
