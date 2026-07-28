module Domain

type TranslationApi =
    | BuiltInAi
    | MyMemory

type TargetUnit =
    | Sentence
    | Paragraph

type ExtensionConfig = {
    HoverDelayMs: int
    Unit: TargetUnit
    PreferredApi: TranslationApi
    MyMemoryEmail: string
}

type TextTarget = {
    OriginalText: string
    ClientX: float
    ClientY: float
    BoundingRect: float * float * float * float
}

type TranslationError =
    | NetworkError of string
    | SameLanguage

type AppState =
    | Idle
    | Hovering of target: TextTarget * timerId: int
    | Translating of target: TextTarget * abortController: obj
    | Displaying of target: TextTarget * translatedText: string
    | SelectedTranslating of target: TextTarget * abortController: obj
    | SelectedDisplaying of target: TextTarget * translatedText: string
    | Error of error: TranslationError

type Event =
    | MouseOverText of target: TextTarget
    | MouseMoveText of target: TextTarget
    | MouseLeave
    | HoverTimeout of target: TextTarget
    | TranslationSuccess of target: TextTarget * translatedText: string
    | TranslationFailure of error: TranslationError
    | TextSelected of target: TextTarget
    | SelectionCleared
