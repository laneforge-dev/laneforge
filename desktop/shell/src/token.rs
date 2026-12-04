pub fn generate() -> String {
    let mut bytes = [0u8; 32];
    getrandom::fill(&mut bytes).expect("the operating system random source is not available");
    bytes.iter().map(|byte| format!("{byte:02x}")).collect()
}

#[cfg(test)]
mod tests {
    use super::generate;

    #[test]
    fn generate_should_return_64_hex_characters() {
        let token = generate();

        assert_eq!(token.len(), 64);
        assert!(token.chars().all(|character| character.is_ascii_hexdigit()));
    }

    #[test]
    fn generate_should_return_different_tokens_when_called_twice() {
        assert_ne!(generate(), generate());
    }
}
