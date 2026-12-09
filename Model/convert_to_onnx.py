
import tensorflow as tf
import tf2onnx
import onnx

model = tf.keras.models.load_model(
    "Saved Model/best_model_version3pakeini.keras"
)

input_signature = [
    tf.TensorSpec(
        shape=[None, 124, 129, 1],
        dtype=tf.float32,
        name="spectrogram"
    )
]

@tf.function(input_signature=input_signature)
def model_function(spectrogram):
    output = model(spectrogram, training=False)
    return {"output": output}


onnx_model, _ = tf2onnx.convert.from_function(
    model_function,
    input_signature=input_signature,
    opset=15
)


onnx.save(onnx_model, "speech_model.onnx")

onnx.checker.check_model(onnx_model)

print("ONNX conversion successful!")
print("Input:", onnx_model.graph.input[0].name)
print("Output:", onnx_model.graph.output[0].name)
