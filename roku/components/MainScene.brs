sub init()
    m.browse = m.top.FindNode("browse")
    m.setup = m.top.FindNode("setup")
    m.player = m.top.FindNode("player")
    m.banner = m.top.FindNode("banner")
    m.busy = m.top.FindNode("busy")
    m.toast = m.top.FindNode("toast")

    m.top.FindNode("spinner").poster.uri = "pkg:/images/spinner.png"
    m.top.FindNode("bannerTimer").ObserveField("fire", "hideBanner")
    m.top.FindNode("toastTimer").ObserveField("fire", "hideToast")

    m.browse.ObserveField("playRequest", "onPlayRequest")
    m.browse.ObserveField("settingsRequested", "onSettingsRequested")
    m.browse.ObserveField("message", "onBrowseMessage")
    m.setup.ObserveField("done", "onSetupDone")
    m.player.ObserveField("state", "onPlayerState")

    m.settings = fsLoadSettings()
    m.playList = invalid ' the category being played, for channel up/down
    m.playIndex = 0

    if fsSettingsProblem(m.settings) = "" then
        loadSource()
    else
        showSetup("")
    end if
end sub

' ---------- loading ----------

sub loadSource()
    showBusy("Loading channels…")
    m.loader = CreateObject("roSGNode", "LoadSourceTask")
    m.loader.settings = m.settings
    m.loader.favorites = fsLoadFavorites().Keys()
    m.loader.ObserveField("finished", "onLoaded")
    m.loader.control = "RUN"
end sub

sub onLoaded()
    loader = m.loader
    m.loader = invalid
    hideBusy()
    if loader.error <> "" then
        showSetup(loader.error)
        return
    end if
    m.browse.content = loader.content
    m.setup.visible = false
    m.browse.visible = true
    m.browse.SetFocus(true)
    showToast(loader.summary)
end sub

' ---------- setup ----------

sub showSetup(message as String)
    m.browse.visible = false
    m.setup.settings = m.settings
    m.setup.message = message
    m.setup.canCancel = m.browse.content <> invalid
    m.setup.visible = true
    m.setup.SetFocus(true)
end sub

sub onSettingsRequested()
    showSetup("")
end sub

sub onSetupDone()
    done = m.setup.done
    if done.cancelled = true then
        ' Back from settings: return to the channels if there are any.
        if m.browse.content <> invalid then
            m.setup.visible = false
            m.browse.visible = true
            m.browse.SetFocus(true)
        end if
        return
    end if
    m.settings = done.settings
    fsSaveSettings(m.settings)
    m.setup.visible = false
    loadSource()
end sub

' ---------- playback ----------

sub onPlayRequest()
    request = m.browse.playRequest
    m.playList = request.list
    playAt(request.index)
end sub

sub playAt(index as Integer)
    count = m.playList.GetChildCount()
    if count = 0 then return
    m.playIndex = (index + count) mod count ' wraps around both ways
    channel = m.playList.GetChild(m.playIndex)

    m.player.control = "stop"
    m.player.content = channel
    m.player.visible = true
    m.player.SetFocus(true)
    m.player.control = "play"

    m.top.FindNode("bannerTitle").text = channel.title
    m.banner.visible = true
    m.top.FindNode("bannerTimer").control = "start"
end sub

sub stopPlayback()
    m.player.control = "stop"
    m.player.visible = false
    m.banner.visible = false
    m.browse.visible = true
    m.browse.SetFocus(true)
end sub

sub onPlayerState()
    if m.player.state = "error" then
        message = "Couldn't play this channel."
        if m.player.errorMsg <> "" then message = message + " (" + m.player.errorMsg + ")"
        stopPlayback()
        showToast(message)
    end if
end sub

' ---------- overlays ----------

sub showBusy(text as String)
    m.top.FindNode("busyText").text = text
    m.busy.visible = true
    m.top.FindNode("spinner").control = "start"
end sub

sub hideBusy()
    m.busy.visible = false
    m.top.FindNode("spinner").control = "stop"
end sub

sub showToast(text as String)
    if text = "" then return
    m.top.FindNode("toastText").text = text
    m.toast.visible = true
    m.top.FindNode("toastTimer").control = "start"
end sub

sub onBrowseMessage()
    showToast(m.browse.message)
end sub

sub hideBanner()
    m.banner.visible = false
end sub

sub hideToast()
    m.toast.visible = false
end sub

' Keys the player doesn't use itself bubble up to here.
function onKeyEvent(key as String, press as Boolean) as Boolean
    if not press or not m.player.visible then return false
    if key = "back" then
        stopPlayback()
        return true
    else if key = "up" or key = "channelup" then
        playAt(m.playIndex - 1)
        return true
    else if key = "down" or key = "channeldown" then
        playAt(m.playIndex + 1)
        return true
    end if
    return false
end function
