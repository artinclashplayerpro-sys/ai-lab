"""Quick test app for ai-lab: loads a small CPU-friendly text model and
serves it through a Gradio interface. Run inside the Codespace with:
    python app.py
"""
import gradio as gr
from transformers import pipeline

MODEL_NAME = "sshleifer/tiny-gpt2"  # small CPU model, good for a quick smoke test

generator = pipeline("text-generation", model=MODEL_NAME)


def generate(prompt: str, max_new_tokens: int = 40) -> str:
    if not prompt.strip():
        return "Please enter a prompt."
    output = generator(prompt, max_new_tokens=max_new_tokens, do_sample=True)
    return output[0]["generated_text"]


demo = gr.Interface(
    fn=generate,
    inputs=[
        gr.Textbox(label="Prompt", placeholder="Type something..."),
        gr.Slider(10, 200, value=40, step=10, label="Max new tokens"),
    ],
    outputs=gr.Textbox(label="Generated text"),
    title="ai-lab: tiny text generator",
    description="A minimal CPU-only test to confirm the environment works.",
)

if __name__ == "__main__":
    demo.launch(server_name="0.0.0.0", server_port=7860)
