import numpy as np
import tensorflow as tf
import sounddevice as sd
import time
from collections import deque



MODEL_PATH = "best_model.keras"

# MODEL_PATH = "speech_recog_model_.keras"
SAMPLE_RATE = 16000
WINDOW_DURATION = 1.0
WINDOW_SAMPLES = int(SAMPLE_RATE * WINDOW_DURATION)
STEP_DURATION = 0.1
STEP_SAMPLES = int(SAMPLE_RATE * STEP_DURATION)

CONFIDENCE_THRESHOLD = 0.80

COOLDOWN = 0.8

CLASSES = [
    "down",
    "go",
    "left",
    "right",
    "stop",
    'unknown',
   
    "up"
]




model = tf.keras.models.load_model(MODEL_PATH)

print("Listening...")
print("Press Ctrl+C to stop.")


def get_spectrogram(audio):

    audio = tf.convert_to_tensor(
        audio,
        dtype=tf.float32
    )

    audio = tf.squeeze(audio)

    spectrogram = tf.signal.stft(
        audio,
        frame_length=255,
        frame_step=128
    )

    spectrogram = tf.abs(spectrogram)

    spectrogram = spectrogram[
        tf.newaxis,
        ...,
        tf.newaxis
    ]

    return spectrogram


def predict(audio):

    spectrogram = get_spectrogram(audio)

    predictions = model.predict(
        spectrogram,
        verbose=0
    )[0]

    index = np.argmax(predictions)

    predicted_class = CLASSES[index]
    confidence = predictions[index]

    return predicted_class, confidence



audio_buffer = deque(
    maxlen=WINDOW_SAMPLES
)


def audio_callback(indata, frames, time_info, status):

    if status:
        print(status)

    

    samples = indata[:, 0]

    audio_buffer.extend(samples)



last_detection_time = 0

try:

 
    with sd.InputStream(
        samplerate=SAMPLE_RATE,
        channels=1,
        dtype="float32",
        blocksize=STEP_SAMPLES,
        callback=audio_callback
    ):

    

        while len(audio_buffer) < WINDOW_SAMPLES:
            time.sleep(0.01)

        print("Microphone ready.")
        print()

        while True:

    
            audio = np.array(
                audio_buffer,
                dtype=np.float32
            )

           

            audio = audio.reshape(
                -1,
                1
            )

        

            predicted_class, confidence = predict(audio)

            current_time = time.time()

     

            # if predicted_class == "_background_noise_":

               
            #     pass


            if confidence < CONFIDENCE_THRESHOLD:

                if (
                    current_time - last_detection_time
                    >= COOLDOWN
                ):

                    print(
                        f"UNKNOWN "
                        f"({predicted_class}: "
                        f"{confidence * 100:.1f}%)"
                    )

                    last_detection_time = current_time

   

           
            else:
                if (current_time - last_detection_time>= COOLDOWN):

                    print(
                        f"{predicted_class.upper()} "
                        f"({confidence * 100:.1f}%)"
                    )

                    last_detection_time = current_time

        

            time.sleep(STEP_DURATION)


except KeyboardInterrupt:

    print()
    print("Stopped.")