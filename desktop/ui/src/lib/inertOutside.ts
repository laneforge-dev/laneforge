export function inertOutside(root: Element): () => void {
  const marked = new Set<Element>();
  const mark = () => {
    for (const element of document.body.children) {
      if (element !== root && !element.contains(root) && !(element instanceof HTMLScriptElement) && !element.hasAttribute("inert")) {
        element.setAttribute("inert", "");
        marked.add(element);
      }
    }
  };

  mark();
  const observer = new MutationObserver(mark);
  observer.observe(document.body, { childList: true });
  return () => {
    observer.disconnect();
    marked.forEach((element) => element.removeAttribute("inert"));
  };
}
