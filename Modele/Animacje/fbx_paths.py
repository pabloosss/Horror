def portable(path, texture):
    # Blender stores both a relative and an absolute texture path. Ship just
    # the portable filename in both slots for a clean import on other machines.
    from io_scene_fbx import parse_fbx, encode_bin
    root,version=parse_fbx.parse(str(path))
    kinds={'B':'bool','C':'char','Z':'int8','Y':'int16','I':'int32','L':'int64',
           'F':'float32','D':'float64','R':'bytes','S':'string','i':'int32_array',
           'l':'int64_array','f':'float32_array','d':'float64_array','b':'bool_array','c':'byte_array'}
    def clone(n):
        node=encode_bin.FBXElem(n.id)
        for t,v in zip(n.props_type,n.props):
            if chr(t)=='S' and v.replace(b'\\',b'/').endswith((b'/'+texture,b'.blend')):
                v=v.replace(b'\\',b'/').rsplit(b'/',1)[-1]
            getattr(node,'add_'+kinds[chr(t)])(v)
        node.elems.extend(clone(e) for e in n.elems)
        return node
    encode_bin.write(str(path),clone(root),version)
