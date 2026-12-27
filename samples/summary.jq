($takeoff[0]) as $project
| [$project.repetitions[] | .globalId as $element | .repeatedIn[] | [., $element]] as $repeated
| [$project.models[]
    | .modelId as $model
    | .takeoff.elements[]
    | select([$model, .globalId] | IN($repeated[]) | not)] as $elements
| .[$id] = {
    elements: ($elements | length),
    withQuantity: ($elements | map(select(.measuredInParts or any(.quantities[]; .used))) | length)
  }
