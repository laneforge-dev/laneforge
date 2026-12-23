function channelHex(value: number): string {
  return Math.round(Math.min(255, Math.max(0, value))).toString(16).padStart(2, "0");
}

export function cssColorToHex(color: string): string | null {
  const match = /rgba?\(\s*([\d.]+)[,\s]+([\d.]+)[,\s]+([\d.]+)(?:\s*[,/]\s*([\d.]+%?))?\s*\)/.exec(color);
  if (!match) {
    return null;
  }

  const [, red, green, blue, alpha] = match;
  const hex = `#${channelHex(Number(red))}${channelHex(Number(green))}${channelHex(Number(blue))}`;
  if (alpha === undefined) {
    return hex;
  }

  const opacity = alpha.endsWith("%") ? Number(alpha.slice(0, -1)) / 100 : Number(alpha);
  return opacity >= 1 ? hex : `${hex}${channelHex(opacity * 255)}`;
}

export function readTokenColor(token: string, fallback: string): string {
  const probe = document.createElement("span");
  probe.style.color = `var(${token})`;
  probe.style.display = "none";
  document.body.append(probe);
  const color = getComputedStyle(probe).color;
  probe.remove();
  return cssColorToHex(color) ?? fallback;
}
