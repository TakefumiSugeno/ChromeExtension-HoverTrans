module HoverTrans.Tests.OptionsTests

open Xunit
open FsUnit
open Domain
open Options

[<Fact>]
let ``Options: configuration defaultValue matches specs`` () =
    defaultValue.HoverDelayMs |> should equal 500
    defaultValue.Unit |> should equal TargetUnit.Sentence
    defaultValue.PreferredApi |> should equal TranslationApi.BuiltInAi
    defaultValue.MyMemoryEmail |> should equal ""
