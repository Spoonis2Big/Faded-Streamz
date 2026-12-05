' Settings and favorites, kept in the Roku registry (per-app storage that survives restarts and updates).
' The registry is private to the app but not encrypted: Roku has no equivalent of Windows DPAPI.
'
' settings: { mode: "xtream" | "m3u", server, username, password, playlistUrl }

function fsRegistry() as Object
    return CreateObject("roRegistrySection", "FadedStreamz")
end function

function fsRegistryRead(key as String) as Dynamic
    section = fsRegistry()
    if not section.Exists(key) then return invalid
    return ParseJson(section.Read(key))
end function

sub fsRegistryWrite(key as String, value as Dynamic)
    section = fsRegistry()
    section.Write(key, FormatJson(value))
    section.Flush()
end sub

function fsNewSettings() as Object
    return { mode: "xtream", server: "", username: "", password: "", playlistUrl: "" }
end function

' The saved settings (always a complete AA; see fsSettingsReady).
function fsLoadSettings() as Object
    settings = fsNewSettings()
    saved = fsRegistryRead("settings")
    if type(saved) = "roAssociativeArray" then
        for each key in settings
            if saved.DoesExist(key) then settings[key] = fsStr(saved[key])
        end for
    end if
    if settings.mode <> "m3u" then settings.mode = "xtream"
    return settings
end function

sub fsSaveSettings(settings as Object)
    fsRegistryWrite("settings", settings)
end sub

' "" when the settings are enough to load channels, otherwise what is missing.
function fsSettingsProblem(settings as Object) as String
    if settings.mode = "m3u" then
        if not fsIsHttpUrl(settings.playlistUrl.Trim()) then return "Enter a playlist URL starting with http:// or https://."
        return ""
    end if
    if settings.server.Trim() = "" then return "Enter the server address."
    if settings.username.Trim() = "" then return "Enter the username."
    if settings.password = "" then return "Enter the password."
    return ""
end function

' Favorite channels as a case-sensitive set of stream URLs.
function fsLoadFavorites() as Object
    favorites = {}
    favorites.SetModeCaseSensitive()
    saved = fsRegistryRead("favorites")
    if type(saved) = "roArray" then
        for each url in saved
            if fsStr(url) <> "" then favorites[fsStr(url)] = true
        end for
    end if
    return favorites
end function

sub fsSaveFavorites(favorites as Object)
    fsRegistryWrite("favorites", favorites.Keys())
end sub
