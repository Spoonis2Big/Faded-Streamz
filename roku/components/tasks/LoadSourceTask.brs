sub init()
    m.top.functionName = "load"
end sub

sub load()
    result = fsLoadChannels(m.top.settings)
    if result.ok then
        m.top.content = fsBuildCatalog(result.channels, m.top.favorites)
        summary = result.channels.Count().ToStr() + " channels"
        if result.skippedVod > 0 then summary = summary + " (movies and series aren't on Roku yet)"
        m.top.summary = summary
    else
        m.top.error = result.error
    end if
    m.top.finished = true
end sub
