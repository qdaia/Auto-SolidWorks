import copy
import unittest

from multibody_inspection import inspection_signature


class MultibodyInspectionTests(unittest.TestCase):
    def setUp(self):
        self.result = dict(geometry=dict(solid_body_count=2), features=[
            dict(name='Sketch1', type='ProfileFeature', sketch_quality=dict(complete=True),
                 dimensions=[dict(name='D1@Sketch1', system_value=.01, equation_controlled=True),
                             dict(name='D2@Sketch1', system_value=.02, equation_controlled=False)]),
            dict(name='Fillet1', type='Fillet', driving_edge_persistent_references=['edge'],
                 dimensions=[])])

    def test_dimension_changes_with_same_count(self):
        for field, value in [('name', 'D3@Sketch1'), ('system_value', .03), ('equation_controlled', False)]:
            with self.subTest(field=field):
                changed = copy.deepcopy(self.result)
                changed['features'][0]['dimensions'][0][field] = value
                self.assertNotEqual(inspection_signature(self.result), inspection_signature(changed))

    def test_dimension_enumeration_order_is_immaterial(self):
        original = inspection_signature(self.result)
        self.result['features'][0]['dimensions'].reverse()
        self.assertEqual(original, inspection_signature(self.result))

    def test_unreadable_sketch_is_not_evidence(self):
        for quality in [None, {'complete': False}, {'error': 'unreadable'}, {'complete': True, 'error': 'failed'}]:
            with self.subTest(quality=quality), self.assertRaisesRegex(RuntimeError, 'sketch'):
                self.result['features'][0]['sketch_quality'] = quality
                inspection_signature(self.result)

    def test_missing_dimensions_or_edges(self):
        for index, field in [(0, 'dimensions'), (1, 'driving_edge_persistent_references')]:
            changed = copy.deepcopy(self.result)
            changed['features'][index][field] = []
            with self.subTest(field=field), self.assertRaises(RuntimeError):
                inspection_signature(changed)


if __name__ == '__main__':
    unittest.main()
