"""Create a tiny UNTRAINED ONNX fixture to verify Unity's 14-input/4-logit contract.

No ML dependencies are required. Never assign this biased fixture as a gameplay policy.
"""
from pathlib import Path
import struct

def varint(value):
    out = bytearray()
    while value > 127:
        out.append((value & 127) | 128)
        value >>= 7
    return bytes(out + bytes([value]))

def integer(field, value):
    return varint(field << 3) + varint(value)

def blob(field, value):
    if isinstance(value, str):
        value = value.encode()
    return varint((field << 3) | 2) + varint(len(value)) + value

def value_info(name, shape):
    dimensions = b"".join(blob(1, integer(1, d)) for d in shape)
    tensor_type = integer(1, 1) + blob(2, dimensions)
    return blob(1, name) + blob(2, blob(1, tensor_type))

def tensor(name, shape, values):
    return (b"".join(integer(1, d) for d in shape) + integer(2, 1)
            + blob(8, name) + blob(9, struct.pack("<" + "f" * len(values), *values)))

def node(inputs, output, operation):
    return b"".join(blob(1, n) for n in inputs) + blob(2, output) + blob(4, operation)

def build():
    graph = (blob(1, node(["observations", "weights"], "hidden", "MatMul"))
             + blob(1, node(["hidden", "bias"], "logits", "Add"))
             + blob(2, "UNTRAINED_POLICY_CONTRACT_FIXTURE")
             + blob(5, tensor("weights", [14, 4], [0.0] * 56))
             + blob(5, tensor("bias", [4], [0.0, 10.0, 20.0, 30.0]))
             + blob(11, value_info("observations", [1, 14]))
             + blob(12, value_info("logits", [1, 4])))
    return integer(1, 8) + blob(2, "UNTRAINED_TEST_FIXTURE") + blob(7, graph) + blob(8, integer(2, 13))

if __name__ == "__main__":
    root = Path(__file__).resolve().parents[3]
    destination = root / "Assets/Sandbox/CombatTest/Fixtures/ChallengePolicyContract.onnx"
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_bytes(build())
    print(f"UNTRAINED contract fixture: {destination} ({destination.stat().st_size} bytes)")
