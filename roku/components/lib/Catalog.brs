' Builds the ContentNode tree the browse screen shows:
'   root
'     All channels      (id "all")        -> channel nodes
'     Favorites         (id "favorites")  -> copies of the favorite channels
'     <each group>      (id "group")      -> copies of its channels, in playlist order
' A node can only have one parent, so groups and favorites hold copies of the channel nodes.
'
' Channel nodes are ContentNodes ready for the Video node: title, url, streamFormat, HDPosterUrl,
' plus isFavorite and tvgId.

function fsBuildCatalog(channels as Object, favoriteUrls as Object) as Object
    favorites = {}
    favorites.SetModeCaseSensitive()
    for each url in favoriteUrls
        favorites[url] = true
    end for

    root = CreateObject("roSGNode", "ContentNode")
    all = fsCatalogCategory(root, "all", "All channels")
    fav = fsCatalogCategory(root, "favorites", "Favorites")

    groups = {}
    groups.SetModeCaseSensitive()
    order = []
    for each c in channels
        node = all.CreateChild("ContentNode")
        node.SetFields({ title: c.name, url: c.url, streamFormat: fsStreamFormat(c.url), HDPosterUrl: c.logo, SDPosterUrl: c.logo, live: true })
        node.AddFields({ isFavorite: favorites.DoesExist(c.url), tvgId: c.tvgId })

        group = c.group
        if group = "" then group = "Uncategorized"
        if not groups.DoesExist(group) then
            groupNode = CreateObject("roSGNode", "ContentNode")
            groupNode.SetFields({ id: "group", title: group })
            groups[group] = groupNode
            order.Push(groupNode)
        end if
        groups[group].AppendChild(node.Clone(false))
        if node.isFavorite then fav.AppendChild(node.Clone(false))
    end for

    for each groupNode in order
        root.AppendChild(groupNode)
    end for
    return root
end function

function fsCatalogCategory(root as Object, id as String, title as String) as Object
    node = root.CreateChild("ContentNode")
    node.SetFields({ id: id, title: title })
    return node
end function
