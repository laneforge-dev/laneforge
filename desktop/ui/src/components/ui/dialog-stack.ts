import { useLayoutEffect, useState } from "react"

export interface DialogLayer {
  stacked: boolean
  behind: boolean
}

const baseLayer: DialogLayer = { stacked: false, behind: false }
const layers: object[] = []
const listeners = new Set<() => void>()

function notify() {
  for (const listener of listeners) {
    listener()
  }
}

function layerOf(layer: object): DialogLayer {
  const index = layers.indexOf(layer)
  return index < 0 ? baseLayer : { stacked: index > 0, behind: index < layers.length - 1 }
}

export function openDialogLayers(): number {
  return layers.length
}

export function DialogLayerMarker({ onChange }: { onChange: (layer: DialogLayer) => void }): null {
  const [layer] = useState(() => ({}))

  useLayoutEffect(() => {
    const report = () => onChange(layerOf(layer))
    layers.push(layer)
    listeners.add(report)
    notify()
    return () => {
      layers.splice(layers.indexOf(layer), 1)
      listeners.delete(report)
      notify()
      onChange(baseLayer)
    }
  }, [layer, onChange])

  return null
}
