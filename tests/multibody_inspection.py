"""Offline checks shared by native multibody readback and its regression tests."""


def inspection_signature(result):
    features = result['features']
    bodies = result['geometry']['solid_body_count']
    if bodies < 2:
        raise RuntimeError('Expected multiple solid bodies')
    sketches = [f['sketch_quality'] for f in features if f.get('sketch_quality') is not None]
    if not any(s.get('complete') is True and not s.get('error') for s in sketches):
        raise RuntimeError('Expected a complete sketch observation')
    if not any(f.get('driving_edge_persistent_references') for f in features):
        raise RuntimeError('Expected an edge-based fillet or chamfer with persistent references')
    if not any(f['dimensions'] for f in features):
        raise RuntimeError('Expected a dimensioned fixture')
    # Compare full dimension records (including system value and equation control).
    # Display dimensions can be enumerated in a different order after reopening.
    return bodies, [(f['name'], f['type'], sorted(f['dimensions'], key=lambda d: d['name']))
                    for f in features]
