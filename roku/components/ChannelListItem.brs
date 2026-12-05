sub init()
    m.highlight = m.top.FindNode("highlight")
    m.logo = m.top.FindNode("logo")
    m.name = m.top.FindNode("name")
    m.star = m.top.FindNode("star")
end sub

sub onContentChange()
    if m.content <> invalid then m.content.UnobserveFieldScoped("isFavorite")
    m.content = m.top.itemContent
    if m.content = invalid then return
    m.name.text = m.content.title
    m.logo.uri = m.content.HDPosterUrl
    m.content.ObserveFieldScoped("isFavorite", "onFavoriteChange")
    onFavoriteChange()
end sub

sub onFavoriteChange()
    m.star.visible = m.content <> invalid and m.content.isFavorite = true
end sub

sub onFocusChange()
    strength = 0.35
    if m.top.listHasFocus then strength = 1.0
    m.highlight.opacity = m.top.focusPercent * strength
end sub
