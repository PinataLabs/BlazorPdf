import { PDFFindController } from "pdfjs-dist/web/pdf_viewer.mjs";

export interface ScrollAlignment {
  readonly block: "start" | "nearest";
  readonly inline?: "center";
}

/**
 * Brings `element` into view by scrolling `container` alone. Native `scrollIntoView` scrolls every
 * scrollable ancestor too, which moves the host page, and the parent page when the viewer is in an iframe.
 */
export function scrollWithin(container: HTMLElement, element: Element, { block, inline }: ScrollAlignment): void {
  const view = container.getBoundingClientRect();
  const target = element.getBoundingClientRect();
  const top = target.top - view.top - container.clientTop;
  const bottom = top + target.height - container.clientHeight;
  const left = target.left - view.left - container.clientLeft;

  const dy = block === "start" ? top : top < 0 ? top : Math.max(bottom, 0);
  const dx = inline === "center" ? left - (container.clientWidth - target.width) / 2 : 0;
  container.scrollBy({ top: dy, left: dx });
}

/** Scrolls each selected match into view within the viewer's own scroll container. */
export class ContainedFindController extends PDFFindController {
  readonly #container: HTMLElement;

  constructor(options: ConstructorParameters<typeof PDFFindController>[0], container: HTMLElement) {
    super(options);
    this.#container = container;
  }

  override scrollMatchIntoView(match: Parameters<PDFFindController["scrollMatchIntoView"]>[0]): void {
    const { element } = match;
    const scrollTarget = {
      scrollIntoView: () => scrollWithin(this.#container, element, { block: "start", inline: "center" }),
    } as HTMLElement;
    super.scrollMatchIntoView({ ...match, element: element && scrollTarget });
  }
}
