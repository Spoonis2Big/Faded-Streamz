sub init()
    m.categories = m.top.FindNode("categories")
    m.channels = m.top.FindNode("channels")
    m.empty = m.top.FindNode("empty")
    m.heading = m.top.FindNode("heading")

    m.categories.ObserveField("itemFocused", "onCategoryFocused")
    m.categories.ObserveField("itemSelected", "onCategorySelected")
    m.channels.ObserveField("itemSelected", "onChannelSelected")
    m.top.ObserveField("focusedChild", "onFocusChanged")

    m.favorites = fsLoadFavorites()
end sub

sub onContentChange()
    root = m.top.content
    m.favoritesNode = invalid
    if root = invalid then return

    ' The category list shows the categories with counts, plus Settings at the end. Its rows point at the
    ' category nodes by index, so the channel nodes are never copied again.
    list = CreateObject("roSGNode", "ContentNode")
    for i = 0 to root.GetChildCount() - 1
        category = root.GetChild(i)
        if category.id = "favorites" then m.favoritesNode = category
        row = list.CreateChild("ContentNode")
        row.title = categoryTitle(category)
    end for
    settingsRow = list.CreateChild("ContentNode")
    settingsRow.title = "⚙  Settings"
    m.categoryRows = list
    m.categories.content = list

    ' Open on All channels, or on Favorites when there are some.
    start = 0
    if m.favoritesNode <> invalid and m.favoritesNode.GetChildCount() > 0 then start = 1
    m.categories.jumpToItem = start
    showCategory(start)
end sub

function categoryTitle(category as Object) as String
    return category.title + "  (" + category.GetChildCount().ToStr() + ")"
end function

' The category node at a row of the category list, or invalid for the Settings row.
function categoryAt(index as Integer) as Dynamic
    root = m.top.content
    if root = invalid or index < 0 or index >= root.GetChildCount() then return invalid
    return root.GetChild(index)
end function

sub showCategory(index as Integer)
    category = categoryAt(index)
    if category = invalid then
        m.channels.content = invalid
        m.empty.text = "Change the server, login or playlist."
        m.empty.visible = true
        m.heading.text = ""
        return
    end if
    m.channels.content = category
    m.heading.text = category.title
    count = category.GetChildCount()
    m.empty.visible = count = 0
    if count = 0 then
        if category.id = "favorites" then
            m.empty.text = "No favorites yet. Press ✱ on a channel to add it."
        else
            m.empty.text = "No channels in this category."
        end if
    end if
end sub

sub onCategoryFocused()
    showCategory(m.categories.itemFocused)
end sub

sub onCategorySelected()
    if categoryAt(m.categories.itemSelected) = invalid then
        m.top.settingsRequested = true
    else if m.channels.content <> invalid and m.channels.content.GetChildCount() > 0 then
        m.channels.SetFocus(true)
    end if
end sub

sub onChannelSelected()
    m.top.playRequest = { list: m.channels.content, index: m.channels.itemSelected }
end sub

sub onFocusChanged()
    ' The scene focuses this screen as a whole: pass focus on to the category list.
    if m.top.HasFocus() then m.categories.SetFocus(true)
end sub

sub toggleFavorite()
    list = m.channels.content
    if list = invalid or list.GetChildCount() = 0 then return
    channel = list.GetChild(m.channels.itemFocused)
    url = channel.url

    if m.favorites.DoesExist(url) then
        m.favorites.Delete(url)
        channel.isFavorite = false
        if m.favoritesNode <> invalid then
            for i = m.favoritesNode.GetChildCount() - 1 to 0 step -1
                if m.favoritesNode.GetChild(i).url = url then m.favoritesNode.RemoveChildIndex(i)
            end for
        end if
        m.top.message = "Removed " + channel.title + " from Favorites"
    else
        m.favorites[url] = true
        channel.isFavorite = true
        if m.favoritesNode <> invalid then m.favoritesNode.AppendChild(channel.Clone(false))
        m.top.message = "Added " + channel.title + " to Favorites"
    end if
    fsSaveFavorites(m.favorites)

    if m.favoritesNode <> invalid then
        for i = 0 to m.top.content.GetChildCount() - 1
            if m.top.content.GetChild(i).id = "favorites" then m.categoryRows.GetChild(i).title = categoryTitle(m.favoritesNode)
        end for
    end if
end sub

function onKeyEvent(key as String, press as Boolean) as Boolean
    if not press then return false
    if m.channels.HasFocus() then
        if key = "left" or key = "back" then
            m.categories.SetFocus(true)
            return true
        else if key = "options" then
            toggleFavorite()
            return true
        end if
    else if m.categories.HasFocus() then
        if key = "right" and m.channels.content <> invalid and m.channels.content.GetChildCount() > 0 then
            m.channels.SetFocus(true)
            return true
        end if
    end if
    return false
end function
