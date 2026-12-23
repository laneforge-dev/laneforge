import { useEffect } from "react"
import { createStore } from "../../state/createStore"

export const openModalCountStore = createStore(0)

type OutsideEvent = CustomEvent<{ originalEvent: Event }>

export function isInsideToaster(target: EventTarget | null): boolean {
  return target instanceof Element && target.closest("[data-sonner-toaster]") !== null
}

export function ignoreToasterInteraction<E extends OutsideEvent>(handler?: (event: E) => void): (event: E) => void {
  return (event) => {
    if (isInsideToaster(event.target) || isInsideToaster(event.detail?.originalEvent?.target ?? null)) {
      event.preventDefault()
      return
    }

    handler?.(event)
  }
}

function useOpenModal(): void {
  useEffect(() => {
    openModalCountStore.set((count) => count + 1)
    return () => openModalCountStore.set((count) => count - 1)
  }, [])
}

export function OpenModalMarker(): null {
  useOpenModal()
  return null
}
