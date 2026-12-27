// FX-FS: F# smoke target for language-detection, outline and breakpoint cases.
module QaFs.Program

let twice value = value * 2

[<EntryPoint>]
let main _ =
    let mutable total = 0
    for i in 0 .. 4 do
        total <- total + twice i // QA:fsLine
    printfn "total=%d" total
    0
