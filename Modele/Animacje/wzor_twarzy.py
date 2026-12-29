"""Store a reusable head in the .blend asset library, outside the Unity scene."""
import bpy
import bmesh
from mathutils import Matrix

NAME = 'Glowa_pasazera'
GROUP = 'Edytuj - Glowa'
PIVOT = (0., .035, 1.510)


def make_template(source):
    # An unlinked local asset can be appended without Marian, his armature,
    # four actions or scene markers. The live FBX still contains a single mesh.
    head = source.copy()
    head.data = source.data.copy()
    head.name = head.data.name = NAME
    head.parent = None
    head.matrix_world = Matrix.Identity(4)
    head.modifiers.clear()
    head.animation_data_clear()
    head.active_shape_key_index = 0
    keys = head.data.shape_keys
    assert keys != source.data.shape_keys
    keys.animation_data_clear()
    head.active_material = source.active_material.copy()
    head.active_material.name = NAME
    # The copied material must follow this head's own transformation.
    for curve in head.active_material.node_tree.animation_data.drivers:
        for variable in curve.driver.variables:
            target = variable.targets[0]
            if target.id == source.data.shape_keys:
                target.id = keys

    bm = bmesh.new()
    bm.from_mesh(head.data)
    weights = bm.verts.layers.deform.active
    group = head.vertex_groups[GROUP].index
    remove = [v for v in bm.verts if group not in v[weights]]
    bmesh.ops.delete(bm, geom=remove, context='VERTS')
    bm.to_mesh(head.data)
    bm.free()
    head.data.transform(Matrix.Translation(tuple(-a for a in PIVOT)), shape_keys=True)
    head.data.update()
    for g in list(head.vertex_groups)[::-1]:
        if not g.name.startswith('Edytuj - '):
            head.vertex_groups.remove(g)
    head.vertex_groups.active_index = head.vertex_groups[GROUP].index
    assert head.data.shape_keys.key_blocks.keys() == source.data.shape_keys.key_blocks.keys()
    head.asset_mark()
    head.asset_data.description = 'Głowa do adaptacji. 21 kształtów twarzy, punkt zaczepienia u nasady szyi.'
    head.use_fake_user = True
    return head
